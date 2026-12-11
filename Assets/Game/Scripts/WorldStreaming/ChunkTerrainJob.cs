using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
namespace FDSGAME.WorldStreaming
{
	public static class ChunkHeightField
	{
		public static float SampleInt(int wx, int wz, uint seed) =>
			(Lattice(wx, wz, 128, seed) * 0.72f + Lattice(wx, wz, 32, seed ^ 0x9E3779B9u) * 0.28f) * StreamingConfig.HeightAmp;
		private static float Lattice(int wx, int wz, int c, uint s)
		{
			var cx = wx >= 0 ? wx / c : (wx - c + 1) / c; var cz = wz >= 0 ? wz / c : (wz - c + 1) / c;
			var fx = (wx - cx * c) / (float)c; var fz = (wz - cz * c) / (float)c;
			var ux = fx * fx * (3f - 2f * fx); var uz = fz * fz * (3f - 2f * fz);
			var a = Hash(cx, cz, s); var b = Hash(cx + 1, cz, s); var d = Hash(cx, cz + 1, s); var e = Hash(cx + 1, cz + 1, s);
			var n0 = a + (b - a) * ux; return n0 + (d + (e - d) * ux - n0) * uz;
		}
		private static float Hash(int x, int z, uint s)
		{
			unchecked
			{
				var h = (uint)x * 0x27D4EB2Du ^ (uint)z * 0x165667B1u ^ s;
				h ^= h >> 15; h *= 0x85EBCA6Bu; h ^= h >> 13; h *= 0xC2B2AE35u; h ^= h >> 16;
				return (h & 0x00FFFFFFu) / 16777215f;
			}
		}
	}
	[BurstCompile]
	public struct ChunkMeshBuildJob : IJob
	{
		public int OriginX, OriginZ, TileSize, Cells;
		public float Skirt; public uint Seed;
		public NativeArray<float3> Verts, Norms; public NativeArray<int> Inds;
		public static void GetCounts(int c, out int v, out int i) { var s = c + 1; v = s * s + s * 4; i = (c * c + c * 4) * 6; }
		public void Execute()
		{
			var s = Cells + 1; var step = TileSize / Cells; var half = TileSize * 0.5f;
			for (var gz = 0; gz < s; gz++)
			{
				var wz = OriginZ + gz * step; var lz = gz * step - half;
				for (var gx = 0; gx < s; gx++)
				{
					var wx = OriginX + gx * step; var idx = gz * s + gx;
					Verts[idx] = new float3(gx * step - half, ChunkHeightField.SampleInt(wx, wz, Seed), lz);
					Norms[idx] = math.normalize(new float3(
						ChunkHeightField.SampleInt(wx - step, wz, Seed) - ChunkHeightField.SampleInt(wx + step, wz, Seed),
						2f * step,
						ChunkHeightField.SampleInt(wx, wz - step, Seed) - ChunkHeightField.SampleInt(wx, wz + step, Seed)));
				}
			}
			var t = 0;
			for (var gz = 0; gz < Cells; gz++)
				for (var gx = 0; gx < Cells; gx++)
				{
					var i0 = gz * s + gx;
					Inds[t++] = i0; Inds[t++] = i0 + s; Inds[t++] = i0 + 1;
					Inds[t++] = i0 + 1; Inds[t++] = i0 + s; Inds[t++] = i0 + s + 1;
				}
			var sb = s * s;
			SkirtEdge(s, 0, 1, ref sb, ref t, false); SkirtEdge(s, Cells * s, 1, ref sb, ref t, true);
			SkirtEdge(s, 0, s, ref sb, ref t, true); SkirtEdge(s, Cells, s, ref sb, ref t, false);
		}
		private void SkirtEdge(int s, int st, int stride, ref int sb, ref int t, bool flip)
		{
			var f = sb;
			for (var i = 0; i < s; i++) { var p = Verts[st + i * stride]; Verts[sb] = new float3(p.x, p.y - Skirt, p.z); Norms[sb++] = Norms[st + i * stride]; }
			for (var i = 0; i < s - 1; i++)
			{
				var a = st + i * stride; var b = a + stride; var c = f + i; var d = c + 1;
				if (flip) { Inds[t++] = a; Inds[t++] = c; Inds[t++] = b; Inds[t++] = b; Inds[t++] = c; Inds[t++] = d; }
				else { Inds[t++] = a; Inds[t++] = b; Inds[t++] = c; Inds[t++] = b; Inds[t++] = d; Inds[t++] = c; }
			}
		}
	}
	[BurstCompile]
	public struct ChunkBakeJob : IJob { public int MeshId; public void Execute() => Physics.BakeMesh(MeshId, false); }
}
