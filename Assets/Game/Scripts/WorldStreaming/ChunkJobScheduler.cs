using System;
using System.Collections.Generic;
using System.Diagnostics;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using static FDSGAME.WorldStreaming.StreamingConfig;
namespace FDSGAME.WorldStreaming
{
	public struct ChunkMeshRequest
	{
		public ChunkKey Key; public int TileSize, Lod; public bool NeedBake, IsCoarse;
		public Mesh TargetMesh; public Action<ChunkMeshRequest> OnReady;
	}
	public sealed class ChunkJobScheduler : IDisposable
	{
		private struct Build { public ChunkMeshRequest R; public JobHandle H; public NativeArray<float3> V, N; public NativeArray<int> I; }
		private struct Bake { public ChunkMeshRequest R; public JobHandle H; }
		private readonly IThermalBudgetProvider _th;
		private readonly Queue<ChunkMeshRequest> _q = new Queue<ChunkMeshRequest>(64);
		private readonly List<Build> _builds = new List<Build>(4);
		private readonly List<Bake> _bakes = new List<Bake>(4);
		private readonly Stopwatch _sw = new Stopwatch();
		public double LastUploadMs { get; private set; }
		public int ActiveJobs => _builds.Count + _bakes.Count;
		public ChunkJobScheduler(IThermalBudgetProvider th) => _th = th;
		public void Enqueue(ChunkMeshRequest r) => _q.Enqueue(r);
		public void Cancel(ChunkKey k, bool c)
		{
			for (var n = _q.Count; n > 0; n--) { var it = _q.Dequeue(); if (!(it.IsCoarse == c && it.Key.Equals(k))) _q.Enqueue(it); }
		}
		private static ChunkMeshBuildJob MakeJob(ChunkKey k, int sz, int cells, out NativeArray<float3> v, out NativeArray<float3> n, out NativeArray<int> i)
		{
			ChunkMeshBuildJob.GetCounts(cells, out var vc, out var ic);
			v = new NativeArray<float3>(vc, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			n = new NativeArray<float3>(vc, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			i = new NativeArray<int>(ic, Allocator.TempJob, NativeArrayOptions.UninitializedMemory);
			return new ChunkMeshBuildJob { OriginX = k.X * sz, OriginZ = k.Z * sz, TileSize = sz, Cells = cells, Skirt = SkirtDepth, Seed = Seed, Verts = v, Norms = n, Inds = i };
		}
		public static void BuildSyncMesh(Mesh m, ChunkKey k, int sz, int cells)
		{
			MakeJob(k, sz, cells, out var v, out var n, out var i).Execute();
			Apply(m, v, n, i, false);
		}
		private static void Apply(Mesh m, NativeArray<float3> v, NativeArray<float3> n, NativeArray<int> i, bool noRead)
		{
			m.Clear(); m.SetVertices(v); m.SetNormals(n); m.SetIndices(i, MeshTopology.Triangles, 0); m.RecalculateBounds(); m.UploadMeshData(noRead);
			v.Dispose(); n.Dispose(); i.Dispose();
		}
		public void Tick()
		{
			_sw.Restart(); var budget = _th.CurrentUploadBudgetMs;
			for (var i = _bakes.Count - 1; i >= 0; i--)
			{
				if (!_bakes[i].H.IsCompleted) continue;
				_bakes[i].H.Complete(); var r = _bakes[i].R; _bakes.RemoveAt(i); r.OnReady?.Invoke(r);
				if (_sw.Elapsed.TotalMilliseconds >= budget) break;
			}
			for (var i = _builds.Count - 1; i >= 0; i--)
			{
				if (_sw.Elapsed.TotalMilliseconds >= budget) break;
				if (!_builds[i].H.IsCompleted) continue;
				var b = _builds[i]; b.H.Complete(); _builds.RemoveAt(i);
				if (b.R.TargetMesh != null)
				{
					Apply(b.R.TargetMesh, b.V, b.N, b.I, !b.R.NeedBake);
					if (b.R.NeedBake) _bakes.Add(new Bake { R = b.R, H = new ChunkBakeJob { MeshId = b.R.TargetMesh.GetInstanceID() }.Schedule() });
					else b.R.OnReady?.Invoke(b.R);
				}
				else { b.V.Dispose(); b.N.Dispose(); b.I.Dispose(); }
			}
			var maxJ = _th.MaxConcurrentJobs;
			while (_q.Count > 0 && ActiveJobs < maxJ)
			{
				var r = _q.Dequeue(); if (r.TargetMesh == null) continue;
				var job = MakeJob(r.Key, r.TileSize, r.IsCoarse ? CoarseCells : CellsForLod(r.Lod), out var v, out var n, out var idx);
				_builds.Add(new Build { R = r, H = job.Schedule(), V = v, N = n, I = idx });
			}
			_sw.Stop(); LastUploadMs = _sw.Elapsed.TotalMilliseconds;
		}
		public void Dispose()
		{
			for (var i = 0; i < _builds.Count; i++) { _builds[i].H.Complete(); _builds[i].V.Dispose(); _builds[i].N.Dispose(); _builds[i].I.Dispose(); }
			for (var i = 0; i < _bakes.Count; i++) _bakes[i].H.Complete();
			_builds.Clear(); _bakes.Clear(); _q.Clear();
		}
	}
}
