using System;
using UnityEngine;
using SyndicateMafia.Core;

namespace SyndicateMafia.Client
{
    /// <summary>
    /// Local-only visual preview HUD. It is deliberately labelled as a preview and does not
    /// impersonate a connected Photon/Agora match. Replace preview actions with authenticated
    /// Fusion requests when the runner/bootstrap and trusted voice service are installed.
    /// </summary>
    public sealed class MafiaNoirHUD : MonoBehaviour
    {
        private enum PreviewPhase { Lobby, RoleReveal, Night, IndividualTurns, Debate, Voting, GameOver }
        private PreviewPhase phase = PreviewPhase.Lobby;
        private float remaining;
        private int activeSeat;
        private int selectedPlayer = -1;
        private int selectedVotes;
        private bool roleVisible;
        private MafiaRole localRole = MafiaRole.Citizen;
        private GUIStyle titleStyle, bodyStyle, smallStyle, buttonStyle, panelStyle, goldStyle;
        private Texture2D panelTexture, goldTexture, darkTexture;
        private MafiaSeatAvatar[] seats = new MafiaSeatAvatar[0];
        private bool stylesReady;

        private static readonly string[] Names =
        {
            "Vito", "Luca", "Rosa", "Enzo", "Nico", "Sofia", "Marco", "Isabella",
            "Sal", "Gianna", "Dante", "Mia", "Rocco", "Clara", "Bruno", "Elena"
        };

        private void OnEnable()
        {
            MafiaSeatAvatar.SeatSelected += HandleSeatSelected;
            seats = FindObjectsOfType<MafiaSeatAvatar>();
            Array.Sort(seats, (a, b) => a.SeatIndex.CompareTo(b.SeatIndex));
        }

        private void OnDisable()
        {
            MafiaSeatAvatar.SeatSelected -= HandleSeatSelected;
        }

        private void Update()
        {
            if (phase == PreviewPhase.Lobby || phase == PreviewPhase.GameOver) return;
            remaining -= Time.deltaTime;
            if (remaining <= 0f) AdvancePhase();
        }

        private void HandleSeatSelected(int playerId)
        {
            selectedPlayer = playerId;
            foreach (var seat in seats)
                if (seat != null) seat.SetSelected(seat.PlayerId == playerId);
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            panelTexture = MakeTexture(new Color(0.035f, 0.045f, 0.06f, 0.94f));
            goldTexture = MakeTexture(new Color(0.52f, 0.34f, 0.12f, 0.98f));
            darkTexture = MakeTexture(new Color(0.012f, 0.016f, 0.024f, 0.94f));
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.91f, 0.77f, 0.51f) } };
            bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, normal = { textColor = new Color(0.88f, 0.87f, 0.82f) } };
            smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, normal = { textColor = new Color(0.65f, 0.66f, 0.67f) } };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, fixedHeight = 42, normal = { textColor = new Color(0.98f, 0.91f, 0.76f), background = goldTexture }, hover = { textColor = Color.white, background = goldTexture } };
            panelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(18, 18, 14, 14), normal = { background = panelTexture, textColor = Color.white } };
            goldStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = new Color(0.84f, 0.64f, 0.30f) } };
            stylesReady = true;
        }

        private static Texture2D MakeTexture(Color color)
        {
            var texture = new Texture2D(1, 1);
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private void OnGUI()
        {
            EnsureStyles();
            float scale = Mathf.Clamp(Screen.width / 1440f, 0.72f, 1.25f);
            Matrix4x4 old = GUI.matrix;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;

            GUI.Box(new Rect(24, 20, 410, 108), GUIContent.none, panelStyle);
            GUI.Label(new Rect(44, 34, 360, 34), "THE SYNDICATE", titleStyle);
            GUI.Label(new Rect(45, 70, 370, 22), "MAFIA NOIR  /  PRIVATE SPEAKEASY", goldStyle);
            GUI.Label(new Rect(45, 96, 370, 18), "LOCAL SCENE PREVIEW  •  NETWORK NOT CONNECTED", smallStyle);

            GUI.Box(new Rect(w - 280, 20, 256, 100), GUIContent.none, panelStyle);
            GUI.Label(new Rect(w - 260, 35, 220, 22), "ROOM  •  NOIR-1930", goldStyle);
            GUI.Label(new Rect(w - 260, 66, 220, 20), seats.Length + " / 16 SEATS", bodyStyle);
            GUI.Label(new Rect(w - 260, 91, 220, 18), "MIC: PREVIEW ONLY", smallStyle);

            DrawPhasePanel(w, h);
            DrawRoster(w, h);
            DrawActionPanel(w, h);
            if (roleVisible) DrawRoleCard(w, h);

            GUI.matrix = old;
        }

        private void DrawPhasePanel(float w, float h)
        {
            GUI.Box(new Rect(w * 0.5f - 155, 22, 310, 92), GUIContent.none, panelStyle);
            GUI.Label(new Rect(w * 0.5f - 130, 34, 260, 24), PhaseName(), titleStyle);
            string time = phase == PreviewPhase.Lobby || phase == PreviewPhase.GameOver ? "--:--" : TimeSpan.FromSeconds(Mathf.Max(0, remaining)).ToString(@"mm\:ss");
            GUI.Label(new Rect(w * 0.5f - 95, 65, 190, 38), time, new GUIStyle(titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 27 });
        }

        private void DrawRoster(float w, float h)
        {
            float x = w - 270;
            float y = h * 0.5f - 170;
            GUI.Box(new Rect(x, y, 246, 350), GUIContent.none, panelStyle);
            GUI.Label(new Rect(x + 18, y + 12, 210, 24), "THE TABLE", goldStyle);
            for (int i = 0; i < seats.Length && i < 16; i++)
            {
                var seat = seats[i];
                string label = (seat != null ? seat.DisplayName : Names[i]) + (selectedPlayer == i + 1 ? "  • SELECTED" : "");
                GUI.Label(new Rect(x + 18, y + 42 + i * 18, 210, 18), label, smallStyle);
            }
        }

        private void DrawActionPanel(float w, float h)
        {
            float panelW = Mathf.Min(760, w - 48);
            float x = (w - panelW) * 0.5f;
            float y = h - 126;
            GUI.Box(new Rect(x, y, panelW, 100), GUIContent.none, panelStyle);
            GUI.Label(new Rect(x + 18, y + 12, panelW - 36, 22), StatusLine(), bodyStyle);

            if (phase == PreviewPhase.Lobby)
            {
                if (GUI.Button(new Rect(x + panelW - 210, y + 48, 190, 40), "START PREVIEW", buttonStyle))
                    StartPreview();
                GUI.Label(new Rect(x + 18, y + 52, panelW - 250, 30), "Enter the room preview. No network players or live voice are connected.", smallStyle);
            }
            else if (phase == PreviewPhase.GameOver)
            {
                if (GUI.Button(new Rect(x + panelW - 210, y + 48, 190, 40), "RESTART PREVIEW", buttonStyle))
                    ResetPreview();
            }
            else
            {
                string action = phase == PreviewPhase.Night ? "SUBMIT NIGHT TARGET" :
                    phase == PreviewPhase.Voting ? "CAST PREVIEW VOTE" :
                    phase == PreviewPhase.IndividualTurns ? "END SPEAKING TURN" : "CONTINUE";
                if (GUI.Button(new Rect(x + panelW - 210, y + 48, 190, 40), action, buttonStyle))
                {
                    if (phase == PreviewPhase.Night || phase == PreviewPhase.Voting)
                        selectedVotes++;
                    AdvancePhase();
                }
                GUI.Label(new Rect(x + 18, y + 52, panelW - 250, 30),
                    selectedPlayer > 0 ? "Selected seat: " + selectedPlayer + "  •  " + selectedVotes + " preview actions" : "Click a seated character to select a target.", smallStyle);
            }
        }

        private void DrawRoleCard(float w, float h)
        {
            float x = w * 0.5f - 155;
            float y = h * 0.5f - 115;
            GUI.Box(new Rect(x, y, 310, 230), GUIContent.none, panelStyle);
            GUI.Label(new Rect(x + 24, y + 24, 260, 28), "YOUR SECRET ROLE", goldStyle);
            GUI.Label(new Rect(x + 24, y + 68, 260, 42), localRole.ToString().ToUpperInvariant(), titleStyle);
            GUI.Label(new Rect(x + 24, y + 112, 260, 50), "This is a local preview card. In multiplayer, only the owning player receives this role.", bodyStyle);
            if (GUI.Button(new Rect(x + 24, y + 174, 262, 38), "CLOSE CARD", buttonStyle)) roleVisible = false;
        }

        private string PhaseName()
        {
            switch (phase)
            {
                case PreviewPhase.Lobby: return "LOBBY";
                case PreviewPhase.RoleReveal: return "ROLE REVEAL";
                case PreviewPhase.Night: return "THE CITY SLEEPS";
                case PreviewPhase.IndividualTurns: return "YOUR TURN";
                case PreviewPhase.Debate: return "OPEN DEBATE";
                case PreviewPhase.Voting: return "VOTE";
                default: return "GAME OVER";
            }
        }

        private string StatusLine()
        {
            switch (phase)
            {
                case PreviewPhase.Lobby: return "A private room. Six to sixteen seats. One city full of secrets.";
                case PreviewPhase.RoleReveal: return "Memorize your role. Keep it secret.";
                case PreviewPhase.Night: return "Syndicate, Doctor and Detective actions are shown as preview only.";
                case PreviewPhase.IndividualTurns: return "Seat " + (activeSeat + 1) + " has the floor. Speaking turn: exactly 60 seconds.";
                case PreviewPhase.Debate: return "The table is open. Make your case before the vote.";
                case PreviewPhase.Voting: return "Choose a seat, then cast your preview vote.";
                default: return "Preview sequence ended.";
            }
        }

        private void StartPreview()
        {
            activeSeat = 0;
            selectedVotes = 0;
            selectedPlayer = -1;
            localRole = (MafiaRole)UnityEngine.Random.Range(0, 5);
            phase = PreviewPhase.RoleReveal;
            remaining = 5f;
            roleVisible = true;
        }

        private void AdvancePhase()
        {
            roleVisible = false;
            switch (phase)
            {
                case PreviewPhase.RoleReveal: phase = PreviewPhase.Night; remaining = 30f; break;
                case PreviewPhase.Night: phase = PreviewPhase.IndividualTurns; activeSeat = 0; remaining = 60f; break;
                case PreviewPhase.IndividualTurns:
                    activeSeat++;
                    if (activeSeat >= Mathf.Max(1, seats.Length)) { phase = PreviewPhase.Debate; remaining = 60f; }
                    else remaining = 60f;
                    break;
                case PreviewPhase.Debate: phase = PreviewPhase.Voting; remaining = 30f; break;
                case PreviewPhase.Voting: phase = PreviewPhase.GameOver; remaining = 0f; break;
            }
        }

        private void ResetPreview()
        {
            phase = PreviewPhase.Lobby;
            remaining = 0f;
            roleVisible = false;
            selectedPlayer = -1;
            selectedVotes = 0;
            foreach (var seat in seats) if (seat != null) seat.SetSelected(false);
        }
    }
}