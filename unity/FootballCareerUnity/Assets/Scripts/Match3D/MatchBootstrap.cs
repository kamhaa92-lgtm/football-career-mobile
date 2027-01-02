using System;
using UnityEngine;
using UnityEngine.UI;
using FootballCareer.Core.Models;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Wires camera rig, HUD clock/score, goal height check (y < 2.44m crossbar!),
    /// full-time whistle at 90:00, and bridges 3D match results back to the Career system.
    /// </summary>
    public class MatchBootstrap : MonoBehaviour
    {
        [SerializeField] private CameraRigController cameraRig;
        [SerializeField] private Transform ball;
        [SerializeField] private Transform heroPlayer;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text clockText;
        [SerializeField] private FCMobileControlsController controls;
        [SerializeField] private MatchAudioDirector audioDirector;
        [SerializeField] private PitchInputController pitchInput;
        [SerializeField] private MatchSceneDiagnosticAndRepair diagnostics;

        [Header("Match Timing")]
        [SerializeField] private float matchSpeedMultiplier = 30f; // 1 real sec = 30 match sec (3-min match)
        [SerializeField] private float crossbarHeight = 2.44f;

        private float _elapsed;
        private float _startMatchSeconds;
        private bool _halfTimeFired;
        private bool _pendingFinish;
        public bool ClockPaused { get; set; }
        private int _homeGoals;
        private int _awayGoals;
        private bool _matchEnded;
        private float _goalCooldown;
        private string _homeLabel = "HOME";
        private string _awayLabel = "AWAY";

        public string HomeLabel => _homeLabel;
        public string AwayLabel => _awayLabel;
        public float MatchSeconds => Mathf.Min(90f * 60f, _startMatchSeconds + _elapsed * matchSpeedMultiplier);
        public string ClockLabel { get { int sec = Mathf.FloorToInt(MatchSeconds); return string.Format("{0:00}:{1:00}", sec / 60, sec % 60); } }

        /// <summary>Phase 2: set score + clock (decisive moments start late, full match length selectable).</summary>
        public void SetScoreAndClock(float startMinute, float speedMultiplier, int homeGoals, int awayGoals)
        {
            _startMatchSeconds = Mathf.Clamp(startMinute, 0f, 89f) * 60f;
            matchSpeedMultiplier = Mathf.Max(1f, speedMultiplier);
            _elapsed = 0f;
            _homeGoals = homeGoals;
            _awayGoals = awayGoals;
            _matchEnded = false;
            _pendingFinish = false;
            _halfTimeFired = startMinute >= 45f;
            _goalCooldown = 0f;
            RefreshScore();
        }

        public void FinishNow()
        {
            if (!_pendingFinish) return;
            _pendingFinish = false;
            OnMatchFinished?.Invoke(_homeGoals, _awayGoals);
        }
        public int HomeGoals => _homeGoals;
        public int AwayGoals => _awayGoals;
        public bool IsMatchEnded => _matchEnded;
        public event Action<int, int> OnMatchFinished;

        private void Start()
        {
            if (diagnostics == null)
                diagnostics = FindFirstObjectByType<MatchSceneDiagnosticAndRepair>();
            if (diagnostics == null)
                diagnostics = gameObject.AddComponent<MatchSceneDiagnosticAndRepair>();
            diagnostics.RunDiagnosticsAndRepair();

            if (ball == null)
            {
                var bGo = GameObject.Find("Ball");
                if (bGo != null) ball = bGo.transform;
            }
            if (pitchInput == null)
                pitchInput = FindFirstObjectByType<PitchInputController>();

            // Apply active career control mode if available (Player/GK/Manager/President)
            var activeSave = GameManager.Instance?.ActiveSave;
            MatchControlMode mode = activeSave != null ? activeSave.PreferredControlMode : MatchControlMode.FullTeam;
            if (pitchInput != null)
            {
                pitchInput.ApplyControlMode(mode);
            }
            else if (cameraRig != null)
            {
                cameraRig.ConfigureForMode(mode, heroPlayer, ball);
            }

            RefreshScore();
        }

        public void SetTeamNames(string homeName, string awayName)
        {
            _homeLabel = string.IsNullOrWhiteSpace(homeName) ? "HOME" : homeName;
            _awayLabel = string.IsNullOrWhiteSpace(awayName) ? "AWAY" : awayName;
            RefreshScore();
        }

        public void ResetMatch()
        {
            _elapsed = 0f;
            _startMatchSeconds = 0f;
            _halfTimeFired = false;
            _pendingFinish = false;
            ClockPaused = false;
            _homeGoals = 0;
            _awayGoals = 0;
            _matchEnded = false;
            _goalCooldown = 0f;
            ResetBallToCenter();
            RefreshScore();
            if (audioDirector != null) audioDirector.PlayWhistle();
        }

        private void Update()
        {
            if (_matchEnded) return;

            if (!ClockPaused) _elapsed += Time.deltaTime;
            if (_goalCooldown > 0f) _goalCooldown -= Time.deltaTime;

            int matchSeconds = Mathf.FloorToInt(MatchSeconds);
            if (clockText != null)
            {
                clockText.text = string.Format("{0:00}:{1:00}", matchSeconds / 60, matchSeconds % 60);
            }

            if (!_halfTimeFired && matchSeconds >= 45 * 60 && !MatchPhase2Controller.IsPlayStopped)
            {
                _halfTimeFired = true;
                MatchPhase2Controller.Instance?.OnHalfTime();
            }

            if (matchSeconds >= 90 * 60)
            {
                _matchEnded = true;
                if (audioDirector != null) audioDirector.OnFullTime();
                bool delay = MatchPhase2Controller.Instance != null &&
                             MatchPhase2Controller.Instance.OnFullTime();
                if (delay) _pendingFinish = true;
                else OnMatchFinished?.Invoke(_homeGoals, _awayGoals);
                return;
            }

            bool lawsAllowGoal = MatchPhase2Controller.Instance == null ||
                MatchPhase2Controller.Instance.State == MatchPhaseState.InPlay ||
                MatchPhase2Controller.Instance.State == MatchPhaseState.Penalty;
            if (ball != null && _goalCooldown <= 0f && lawsAllowGoal)
            {
                // FIX: check crossbar height (y <= 2.44m) so shots over the bar don't count as goals!
                bool insideGoalMouth = Mathf.Abs(ball.position.z) < 3.66f && ball.position.y >= -0.2f && ball.position.y <= crossbarHeight;
                if (insideGoalMouth && ball.position.x > 52.5f) Goal(true);
                else if (insideGoalMouth && ball.position.x < -52.5f) Goal(false);
            }
        }

        private void Goal(bool homeScored)
        {
            _goalCooldown = 2.0f;
            if (homeScored) _homeGoals++; else _awayGoals++;
            RefreshScore();
            if (audioDirector != null) audioDirector.OnGoal();
            if (MatchPhase2Controller.Instance != null && MatchPhase2Controller.Instance.State != MatchPhaseState.PreMatch)
                MatchPhase2Controller.Instance.OnGoalScored(homeScored); // celebration + kickoff reset
            else
                ResetBallToCenter();
        }

        private void ResetBallToCenter()
        {
            if (ball == null) return;
            ball.position = new Vector3(0f, 0.35f, 0f);
            var rb = ball.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        public void OnShootButton()
        {
            if (controls != null) controls.OnPressShoot(0.72f);
        }

        private void RefreshScore()
        {
            if (scoreText != null)
                scoreText.text = $"{_homeLabel} {_homeGoals} - {_awayGoals} {_awayLabel}";
        }
    }
}
