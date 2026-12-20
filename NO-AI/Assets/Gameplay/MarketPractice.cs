using UnityEngine;

namespace Signa
{
    public sealed partial class DroneCrossing
    {
        // The only guided flight now starts on the mission roof. Preserve
        // read-only signals consumed by the original visual prefabs.
        public bool OnPracticeFlight => false;
        public bool AtPracticePad => false;
        public bool AtDrillPad => false;
        public bool PracticeTransfer => false;
        public bool IsDrill => false;

        public void PreviewTransfer(bool onRoof)
        {
            if (State == LinkState.Ready) handoff?.Park(onRoof);
        }
    }
}
