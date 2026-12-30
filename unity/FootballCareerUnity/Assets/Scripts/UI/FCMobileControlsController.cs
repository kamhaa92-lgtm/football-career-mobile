using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    [Serializable]
    public class BoundControlButton
    {
        public ControlButtonId ButtonId;
        public RectTransform Rect;
        public CanvasGroup CanvasGroup;
    }

    /// <summary>
    /// FC Mobile-exact Attack / Defense / Goalkeeper button controller.
    /// Automatically swaps Attack vs Defense clusters based on possession,
    /// and applies saved position, scale, opacity, and visibility per button.
    /// </summary>
    public class FCMobileControlsController : MonoBehaviour
    {
        [Header("Scene Links")]
        [SerializeField] private MatchAIController matchAI;
        [SerializeField] private PitchInputController pitchInput;

        [Header("Context Clusters")]
        [SerializeField] private GameObject joystickContainer;
        [SerializeField] private GameObject attackCluster;
        [SerializeField] private GameObject defenseCluster;
        [SerializeField] private GameObject goalkeeperCluster;

        [Header("Customizable Buttons")]
        [SerializeField] private List<BoundControlButton> boundButtons = new List<BoundControlButton>();

        private void Start()
        {
            ApplySavedLayout();
        }

        private void Update()
        {
            if (pitchInput == null) return;
            var mode = pitchInput.ActiveControlMode;

            if (mode == MatchControlMode.Spectate)
            {
                SetClusters(false, false, false, false);
                return;
            }

            if (mode == MatchControlMode.LockToGoalkeeper)
            {
                SetClusters(true, false, false, true);
                return;
            }

            bool attacking = matchAI == null || matchAI.HomeHasPossession;
            SetClusters(true, attacking, !attacking, false);
        }

        public void ApplySavedLayout()
        {
            var layout = GameManager.Instance?.ActiveSave?.ControlLayout ?? ControlLayoutConfig.CreateDefaultFcMobileLayout();
            foreach (var bound in boundButtons)
            {
                if (bound.Rect == null) continue;
                var cfg = layout.GetButton(bound.ButtonId);
                if (cfg == null) continue;

                bound.Rect.anchorMin = new Vector2(cfg.AnchorX, cfg.AnchorY);
                bound.Rect.anchorMax = new Vector2(cfg.AnchorX, cfg.AnchorY);
                bound.Rect.anchoredPosition = Vector2.zero;
                bound.Rect.localScale = Vector3.one * cfg.Scale;
                bound.Rect.gameObject.SetActive(cfg.IsVisible);

                if (bound.CanvasGroup != null)
                {
                    bound.CanvasGroup.alpha = cfg.Opacity;
                }
            }
        }

        // ---- FC Mobile Attack Buttons ----
        public void OnPressPass() => pitchInput?.ActionPass(throughBall: false);
        public void OnPressThrough() => pitchInput?.ActionPass(throughBall: true);
        public void OnPressShoot(float charge01 = 0.72f) => pitchInput?.ActionShoot(charge01);
        public void OnPressSprintSkill(bool held) => pitchInput?.SetMoveInput(Vector2.zero, held);

        // ---- FC Mobile Defense Buttons ----
        public void OnPressSwitchPlayer() => pitchInput?.ActionSwitchPlayer();
        public void OnPressTackle() => pitchInput?.ActionPass(throughBall: false); // Wire to tackle hitbox/animation
        public void OnPressSprintContain(bool held) => pitchInput?.SetMoveInput(Vector2.zero, held);
        public void OnPressSecondDefender() { /* Triggers secondary AI press on ball carrier */ }

        // ---- Goalkeeper Lock Buttons ----
        public void OnPressGkDiveLeft() => pitchInput?.ActionGoalkeeperDive(-1f);
        public void OnPressGkDiveRight() => pitchInput?.ActionGoalkeeperDive(1f);
        public void OnPressGkRush() => pitchInput?.SetMoveInput(Vector2.up, true);
        public void OnPressGkClaimHigh() => pitchInput?.ActionGoalkeeperDive(0f);
        public void OnPressGkDistribute() => pitchInput?.ActionPass(throughBall: true);

        private void SetClusters(bool showJoy, bool showAtk, bool showDef, bool showGk)
        {
            if (joystickContainer != null && joystickContainer.activeSelf != showJoy) joystickContainer.SetActive(showJoy);
            if (attackCluster != null && attackCluster.activeSelf != showAtk) attackCluster.SetActive(showAtk);
            if (defenseCluster != null && defenseCluster.activeSelf != showDef) defenseCluster.SetActive(showDef);
            if (goalkeeperCluster != null && goalkeeperCluster.activeSelf != showGk) goalkeeperCluster.SetActive(showGk);
        }
    }
}
