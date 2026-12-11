using System;
namespace FDSGAME.WorldStreaming
{
	public enum ThermalLevel : byte { None = 0, Light = 1, Moderate = 2, Severe = 3 }
	public readonly struct ChunkKey : IEquatable<ChunkKey>
	{
		public readonly int X, Z;
		public ChunkKey(int x, int z) { X = x; Z = z; }
		public bool Equals(ChunkKey o) => X == o.X && Z == o.Z;
		public override bool Equals(object o) => o is ChunkKey k && Equals(k);
		public override int GetHashCode() => unchecked((X * 397) ^ Z);
		public override string ToString() => $"({X},{Z})";
	}
	public static class StreamingConfig
	{
		public const int WorldSizeM = 1024, ChunkSizeM = 64, CoarseSizeM = 128;
		public const int HalfChunks = WorldSizeM / (2 * ChunkSizeM);
		public const int HalfCoarse = WorldSizeM / (2 * CoarseSizeM);
		public const float ShiftThreshold = ChunkSizeM * 0.5f;
		public const int PhysicsRing = 1, PrefetchRing = 2, VisualRing = 6;
		public const float Lod0Dist = 128f, Lod1Dist = 256f, Lod2Dist = 384f;
		public const int Lod0Cells = 16, Lod1Cells = 8, Lod2Cells = 4, CoarseCells = 4;
		public const float SkirtDepth = 3f;
		public const double UploadBudgetMs = 1.5, ThrottledUploadMs = 1.0;
		public const int MaxJobsNone = 3, MaxJobsLight = 2, MaxJobsMod = 1;
		public const float PollSec = 2f, EmaAlpha = 0.08f, EmaLightMs = 22f, EmaModMs = 34f;
		public const float RunDurationSec = 900f;
		public const int FrameCap = 2048;
		public const string TelemetryDir = "P1_Telemetry";
		public const uint Seed = 20261212u;
		public const float HeightAmp = 10f;
		public static int CellsForLod(int lod) => lod <= 0 ? Lod0Cells : (lod == 1 ? Lod1Cells : Lod2Cells);
		public static bool InBounds(ChunkKey k) =>
			k.X >= -HalfChunks && k.X < HalfChunks && k.Z >= -HalfChunks && k.Z < HalfChunks;
	}
}
