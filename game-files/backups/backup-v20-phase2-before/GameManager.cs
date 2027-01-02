using System;
using System.IO;
using UnityEngine;
using FootballCareer.Core.Data;
using FootballCareer.Core.Models;
using FootballCareer.Core.Persistence;
using FootballCareer.Core.Simulation;

namespace FootballCareer.Unity
{
    /// <summary>
    /// Root offline game coordinator bridging Unity 3D scenes with FootballCareer.Core.
    /// Supports Player, Goalkeeper, Manager, and Club President careers with full local saving.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Active Career State")]
        public CareerMode StartingMode = CareerMode.Manager;
        public string StartingClubId = "cairo_pharaohs";
        public string StartingPersonName = "Coach Karim";
        public Position StartingPlayerPosition = Position.ST;

        public CareerEngine Engine { get; private set; }
        public CareerSave ActiveSave { get; private set; }
        public LocalSaveService SaveService { get; private set; }

        public event Action<MatchControlMode> OnControlModeChanged;
        public event Action<string> OnStatusNotification;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            Engine = new CareerEngine();
            var saveDir = Path.Combine(Application.persistentDataPath, "saves");
            SaveService = new LocalSaveService(saveDir);
        }

        public void StartNewCareer(CareerMode mode, string clubId, string personName, Position pos = Position.ST)
        {
            var db = DatabaseLoader.CreateDefaultFictionalLeague();
            ActiveSave = Engine.StartNewCareer(mode, db, clubId, personName, pos);
            SaveGame(1);
            OnControlModeChanged?.Invoke(ActiveSave.PreferredControlMode);
            OnStatusNotification?.Invoke($"Started {mode} career as {personName}.");
        }

        public bool SetMatchControlMode(MatchControlMode mode)
        {
            if (ActiveSave == null) return false;
            var (ok, msg) = Engine.SetMatchControlMode(ActiveSave, mode);
            if (ok)
            {
                OnControlModeChanged?.Invoke(mode);
            }
            OnStatusNotification?.Invoke(msg);
            return ok;
        }

        public void SaveGame(int slot = 1)
        {
            if (ActiveSave == null) return;
            SaveService.Save(ActiveSave, slot);
        }

        public void LoadGame(int slot = 1)
        {
            ActiveSave = SaveService.Load(slot);
            OnControlModeChanged?.Invoke(ActiveSave.PreferredControlMode);
        }
    }
}
