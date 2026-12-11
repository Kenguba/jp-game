using System;
using System.Collections.Generic;
using UnityEngine;
using FDSGAME.Player;
using static FDSGAME.WorldStreaming.StreamingConfig;
namespace FDSGAME.WorldStreaming
{
	public class WorldChunkStreamer : MonoBehaviour
	{
		private sealed class Slot { public ChunkKey Key; public GameObject Go; public MeshRenderer Ren; public MeshCollider Col; public Mesh Mesh; public int Lod; public bool Baked, ColOn; }
		private Transform _player, _chunkRoot, _coarseRoot;
		private CharacterController _cc;
		private CameraFollow _cam;
		private PlayerVisual _vis;
		private Material _mat;
		private IThermalBudgetProvider _th;
		private ChunkJobScheduler _sched;
		private readonly Dictionary<ChunkKey, Slot> _chunks = new Dictionary<ChunkKey, Slot>(169), _coarse = new Dictionary<ChunkKey, Slot>(64);
		private readonly Stack<Slot> _pool = new Stack<Slot>(64);
		private readonly List<ChunkKey> _rm = new List<ChunkKey>(64);
		public ChunkKey Origin { get; private set; }
		public IThermalBudgetProvider Thermal => _th;
		public ChunkJobScheduler Scheduler => _sched;
		public int ActiveChunks => _chunks.Count;
		public int ActivePhysics { get; private set; }
		public event Action<ChunkKey> OnChunkCrossed;
		public void Initialize(Transform player, CameraFollow cam, PlayerVisual vis, IThermalBudgetProvider th = null)
		{
			_player = player; _cc = player != null ? player.GetComponent<CharacterController>() : null;
			_cam = cam; _vis = vis; _th = th ?? new AndroidThermalBudgetProvider(); _sched = new ChunkJobScheduler(_th);
			_chunkRoot = new GameObject("TerrainChunks").transform; _chunkRoot.SetParent(transform, false);
			_coarseRoot = new GameObject("CoarseBackdrop").transform; _coarseRoot.SetParent(transform, false);
			var sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Universal Render Pipeline/Simple Lit") ?? Shader.Find("Standard");
			_mat = new Material(sh) { color = new Color(0.46f, 0.58f, 0.36f, 1f) };
			Origin = new ChunkKey(0, 0);
			for (var z = -HalfCoarse; z < HalfCoarse; z++)
				for (var x = -HalfCoarse; x < HalfCoarse; x++)
				{
					var k = new ChunkKey(x, z); var s = Acquire(_coarseRoot, false); s.Key = k;
					s.Go.transform.localPosition = LocalPos(k, CoarseSizeM) + Vector3.down * 0.25f;
					_coarse[k] = s;
					_sched.Enqueue(new ChunkMeshRequest { Key = k, TileSize = CoarseSizeM, Lod = 2, IsCoarse = true, TargetMesh = s.Mesh, OnReady = r => { if (_coarse.TryGetValue(r.Key, out var c)) c.Ren.enabled = true; } });
				}
			RefreshRings(true);
		}
		private void Update()
		{
			if (_sched == null || _player == null) return;
			_th.Tick(Time.unscaledDeltaTime);
			var p = _player.position;
			var dx = p.x >= ShiftThreshold ? 1 : (p.x < -ShiftThreshold ? -1 : 0);
			var dz = p.z >= ShiftThreshold ? 1 : (p.z < -ShiftThreshold ? -1 : 0);
			if (dx != 0 || dz != 0)
			{
				var next = new ChunkKey(Origin.X + dx, Origin.Z + dz);
				if (InBounds(next))
				{
					Origin = next;
					var shift = new Vector3(-dx * ChunkSizeM, 0f, -dz * ChunkSizeM);
					if (_cc != null) _cc.enabled = false;
					_player.position += shift;
					if (_cc != null) _cc.enabled = true;
					foreach (var kv in _chunks) kv.Value.Go.transform.localPosition = LocalPos(kv.Key, ChunkSizeM);
					foreach (var kv in _coarse) kv.Value.Go.transform.localPosition = LocalPos(kv.Key, CoarseSizeM) + Vector3.down * 0.25f;
					if (_cam != null) _cam.ShiftOrigin(shift);
					if (_vis != null) _vis.ShiftOrigin(shift);
					RefreshRings(false);
					OnChunkCrossed?.Invoke(Origin);
				}
			}
			_sched.Tick();
		}
		private void RefreshRings(bool syncCenter)
		{
			_rm.Clear();
			foreach (var kv in _chunks) if (Cheb(kv.Key, Origin) > VisualRing || !InBounds(kv.Key)) _rm.Add(kv.Key);
			for (var i = 0; i < _rm.Count; i++) { _sched.Cancel(_rm[i], false); Release(_chunks[_rm[i]]); _chunks.Remove(_rm[i]); }
			var phys = 0;
			for (var dz = -VisualRing; dz <= VisualRing; dz++)
				for (var dx = -VisualRing; dx <= VisualRing; dx++)
				{
					var k = new ChunkKey(Origin.X + dx, Origin.Z + dz);
					if (!InBounds(k)) continue;
					var dist = Mathf.Sqrt(dx * dx + dz * dz) * ChunkSizeM;
					if (dist > Lod2Dist) continue;
					var cheb = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dz));
					var lod = dist <= Lod0Dist ? 0 : (dist <= Lod1Dist ? 1 : 2);
					var inPhys = cheb <= PhysicsRing; var inPre = cheb <= PrefetchRing;
					if (!_chunks.TryGetValue(k, out var s))
					{
						s = Acquire(_chunkRoot, true); s.Key = k; s.Lod = lod;
						s.Go.transform.localPosition = LocalPos(k, ChunkSizeM); _chunks[k] = s;
						if (syncCenter && dx == 0 && dz == 0) BuildSync(s);
						else Queue(s, inPre);
					}
					else if (s.Lod != lod || (inPre && !s.Baked))
					{
						s.Lod = lod;
						Queue(s, inPre);
					}
					var on = inPhys && s.Baked;
					if (s.Col != null && s.ColOn != on) { s.Col.enabled = on; s.ColOn = on; }
					if (on) phys++;
				}
			ActivePhysics = phys;
			var ox = Origin.X * ChunkSizeM + ShiftThreshold; var oz = Origin.Z * ChunkSizeM + ShiftThreshold;
			foreach (var kv in _coarse)
			{
				var cx = kv.Key.X * CoarseSizeM + CoarseSizeM * 0.5f - ox; var cz = kv.Key.Z * CoarseSizeM + CoarseSizeM * 0.5f - oz;
				kv.Value.Go.SetActive(cx * cx + cz * cz > Lod1Dist * Lod1Dist);
			}
		}
		private void Queue(Slot s, bool bake) => _sched.Enqueue(new ChunkMeshRequest { Key = s.Key, TileSize = ChunkSizeM, Lod = s.Lod, NeedBake = bake, TargetMesh = s.Mesh, OnReady = OnChunkReady });
		private void BuildSync(Slot s)
		{
			ChunkJobScheduler.BuildSyncMesh(s.Mesh, s.Key, ChunkSizeM, CellsForLod(s.Lod));
			Physics.BakeMesh(s.Mesh.GetInstanceID(), false);
			s.Baked = true; s.Ren.enabled = true; s.Col.sharedMesh = s.Mesh; s.Col.enabled = true; s.ColOn = true;
		}
		private void OnChunkReady(ChunkMeshRequest r)
		{
			if (!_chunks.TryGetValue(r.Key, out var s)) return;
			s.Ren.enabled = true;
			if (!r.NeedBake || s.Col == null) return;
			s.Baked = true; s.Col.sharedMesh = s.Mesh;
			var on = Cheb(r.Key, Origin) <= PhysicsRing;
			if (s.ColOn != on) { s.Col.enabled = on; s.ColOn = on; ActivePhysics += on ? 1 : -1; }
		}
		private Vector3 LocalPos(ChunkKey k, int sz) => new Vector3(k.X * sz + sz * 0.5f - (Origin.X * ChunkSizeM + ShiftThreshold), 0f, k.Z * sz + sz * 0.5f - (Origin.Z * ChunkSizeM + ShiftThreshold));
		private static int Cheb(ChunkKey a, ChunkKey b) => Mathf.Max(Mathf.Abs(a.X - b.X), Mathf.Abs(a.Z - b.Z));
		private Slot Acquire(Transform p, bool col)
		{
			if (_pool.Count > 0)
			{
				var s = _pool.Pop(); s.Go.transform.SetParent(p, false); s.Go.SetActive(true);
				s.Ren.enabled = false; s.Baked = false; s.ColOn = false; if (s.Col != null) s.Col.enabled = false; return s;
			}
			var go = new GameObject("Chunk"); go.transform.SetParent(p, false);
			var mf = go.AddComponent<MeshFilter>(); var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = _mat; mr.enabled = false;
			var m = new Mesh { name = "ChunkMesh" }; mf.sharedMesh = m;
			var mc = col ? go.AddComponent<MeshCollider>() : null; if (mc != null) mc.enabled = false;
			return new Slot { Go = go, Ren = mr, Col = mc, Mesh = m };
		}
		private void Release(Slot s)
		{
			s.Baked = false; s.ColOn = false; if (s.Col != null) { s.Col.enabled = false; s.Col.sharedMesh = null; }
			s.Mesh.Clear(); s.Go.SetActive(false); _pool.Push(s);
		}
		private void OnDestroy()
		{
			_sched?.Dispose(); _th?.Dispose();
			foreach (var kv in _chunks) if (kv.Value.Mesh != null) Destroy(kv.Value.Mesh);
			foreach (var kv in _coarse) if (kv.Value.Mesh != null) Destroy(kv.Value.Mesh);
			while (_pool.Count > 0) { var s = _pool.Pop(); if (s.Mesh != null) Destroy(s.Mesh); }
			if (_mat != null) Destroy(_mat);
		}
	}
}
