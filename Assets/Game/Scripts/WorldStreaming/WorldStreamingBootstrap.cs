using UnityEngine;
using FDSGAME.Player;
using static FDSGAME.WorldStreaming.StreamingConfig;
namespace FDSGAME.WorldStreaming
{
	public class WorldStreamingBootstrap : MonoBehaviour
	{
		private PlayerController _pc;
		private CharacterController _cc;
		private WorldChunkStreamer _st;
		private bool _autoWalk;
		private float _dir = 1f;
		private void Awake()
		{
			var lgo = new GameObject("SunLight");
			var lt = lgo.AddComponent<Light>(); lt.type = LightType.Directional; lt.intensity = 1.1f;
			lgo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
			var pgo = new GameObject("StreamingPlayer"); pgo.tag = "Player";
			pgo.transform.position = new Vector3(0f, ChunkHeightField.SampleInt(32, 32, Seed) + 1.5f, 0f);
			_cc = pgo.AddComponent<CharacterController>(); _cc.height = 2f; _cc.center = Vector3.zero;
			_pc = pgo.AddComponent<PlayerController>();
			var vis = pgo.AddComponent<PlayerVisual>(); vis.Init(null);
			var cgo = new GameObject("MainCamera"); cgo.tag = "MainCamera";
			cgo.AddComponent<Camera>(); cgo.AddComponent<AudioListener>();
			var cam = cgo.AddComponent<CameraFollow>(); cam.target = pgo.transform;
			cgo.transform.position = pgo.transform.position + cam.offset;
			cgo.transform.LookAt(pgo.transform.position);
			var sgo = new GameObject("WorldChunkStreamer");
			_st = sgo.AddComponent<WorldChunkStreamer>();
			_st.Initialize(pgo.transform, cam, vis);
			sgo.AddComponent<StreamingTelemetry>().Initialize(_st, () => _autoWalk, () => _autoWalk = !_autoWalk);
		}
		private void Update()
		{
			if (!_autoWalk || _cc == null || _st == null) return;
			var wx = _st.Origin.X * ChunkSizeM + _pc.transform.position.x;
			if (wx > 448f) _dir = -1f; else if (wx < -448f) _dir = 1f;
			_cc.Move(new Vector3(_dir * _pc.moveSpeed, 0f, 0f) * Mathf.Min(Time.deltaTime, 0.05f));
		}
	}
}
