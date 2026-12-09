using System.Collections.Generic;
using UnityEngine;
using FDSGAME.Core;

namespace FDSGAME.World
{
    /// <summary>
    /// A gate between island zones. The gate for row N starts locked and opens
    /// when row N-1 is cleared (GameManager calls the static OpenRow). Open
    /// state is visual (gate object lowers/disappears) plus the collider goes.
    /// </summary>
    public class ZoneGate : MonoBehaviour
    {
        [Tooltip("Row this gate leads INTO. Row 0's zone has no gate.")]
        public int leadsToRow = 1;
        public GameObject gateVisual;

        private static readonly List<ZoneGate> All = new List<ZoneGate>();
        private Collider _collider;
        public bool IsOpen { get; private set; }

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            All.Add(this);
        }

        private void OnDestroy() => All.Remove(this);

        private void Start()
        {
            // Open from the start when GameManager already has this
            // row unlocked (development mode: all of them).
            var unlocked = GameManager.Instance != null
                ? GameManager.Instance.UnlockedRow
                : KanaData.RowCount - 1;
            if (leadsToRow <= unlocked) Open();
        }

        public static void OpenRow(int row)
        {
            foreach (var gate in All)
                if (gate.leadsToRow == row)
                    gate.Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            if (_collider != null) _collider.enabled = false;
            if (gateVisual != null) gateVisual.SetActive(false);
            Debug.Log($"[ZoneGate] gate to row {leadsToRow} opened");
        }
    }
}
