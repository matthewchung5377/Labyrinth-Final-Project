using UnityEngine;
using UnityEngine.InputSystem;

namespace Labyrinth
{
    public class PrototypeHUD : MonoBehaviour
    {
        public LabyrinthGame game;
        public TextMesh worldText;
        void Update()
        {
            if (!game) return;
            if (Keyboard.current != null)
            {
                if (Keyboard.current.escapeKey.wasPressedThisFrame) game.TogglePause();
                if (Keyboard.current.enterKey.wasPressedThisFrame && game.State != LabyrinthGame.RunState.Playing && game.State != LabyrinthGame.RunState.Paused) game.StartGame();
            }
            string status = game.IsPlaying ? "Find the green exit  |  Esc: Pause" : game.State == LabyrinthGame.RunState.Ready ? "Stand upright, then start" : game.State == LabyrinthGame.RunState.Paused ? "PAUSED  |  Esc: Resume" : game.State == LabyrinthGame.RunState.Won ? "YOU ESCAPED!" : "GAME OVER";
            if (worldText) worldText.text = $"{status}\nLives: {game.Lives} / {game.startingLives}    Time: {game.Elapsed:0.0}s";
        }
        void OnGUI()
        {
            if (!game) return;
            GUILayout.BeginArea(new Rect(15, 15, 430, 175), GUI.skin.box);
            GUILayout.Label($"LABYRINTH | {game.State} | Lives {game.Lives} | {game.Elapsed:0.0}s");
            GUILayout.Label("WASD move | Hold RMB look | Q/E turn | Left Ctrl duck");
            if (game.IsPlaying && GUILayout.Button("Pause (Esc)")) game.TogglePause();
            else if (game.State == LabyrinthGame.RunState.Paused)
            {
                if (GUILayout.Button("Resume (Esc)")) game.TogglePause();
                if (GUILayout.Button("Restart")) game.StartGame();
            }
            else if (GUILayout.Button("Stand upright: Start / Restart (Enter)")) game.StartGame();
            GUILayout.EndArea();
        }
    }
}
