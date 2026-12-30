using UnityEngine;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Thin UI binding layer connecting mobile HUD buttons (Arabic/English) to GameManager & PitchInputController.
    /// Wire these public methods directly to uGUI Buttons / Touch Controls.
    /// </summary>
    public class MatchHUDController : MonoBehaviour
    {
        [SerializeField] private PitchInputController pitchInput;

        public void OnSelectFullTeamControl()
        {
            if (GameManager.Instance != null && GameManager.Instance.SetMatchControlMode(MatchControlMode.FullTeam))
            {
                pitchInput?.ApplyControlMode(MatchControlMode.FullTeam);
            }
        }

        public void OnSelectSpectateMode()
        {
            if (GameManager.Instance != null && GameManager.Instance.SetMatchControlMode(MatchControlMode.Spectate))
            {
                pitchInput?.ApplyControlMode(MatchControlMode.Spectate);
            }
        }

        public void OnSelectLockToPlayer()
        {
            if (GameManager.Instance != null && GameManager.Instance.SetMatchControlMode(MatchControlMode.LockToPlayer))
            {
                pitchInput?.ApplyControlMode(MatchControlMode.LockToPlayer);
            }
        }

        public void OnSelectLockToGoalkeeper()
        {
            if (GameManager.Instance != null && GameManager.Instance.SetMatchControlMode(MatchControlMode.LockToGoalkeeper))
            {
                pitchInput?.ApplyControlMode(MatchControlMode.LockToGoalkeeper);
            }
        }

        public void OnManagerChangeTactics(int formationIndex, int styleIndex)
        {
            var gm = GameManager.Instance;
            if (gm?.ActiveSave == null) return;

            var club = gm.Engine.GetControlledClub(gm.ActiveSave);
            var plan = club.TacticalPlan;
            plan.Formation = (Formation)formationIndex;
            plan.Style = (TacticalStyle)styleIndex;
            gm.Engine.UpdateTacticalPlan(gm.ActiveSave, plan);
        }

        public void OnPlayerFollowCoachInstruction(string instructionId, bool followed)
        {
            var gm = GameManager.Instance;
            if (gm?.ActiveSave == null) return;
            gm.Engine.ResolveCoachInstruction(gm.ActiveSave, instructionId, followed);
        }
    }
}
