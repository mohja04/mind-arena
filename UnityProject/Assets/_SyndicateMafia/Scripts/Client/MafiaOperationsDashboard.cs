#if PHOTON_FUSION
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using SyndicateMafia.Core;
using SyndicateMafia.Networking;


namespace SyndicateMafia.Client
{
    /// <summary>
    /// Runtime-generated 16-slot Noir Luxury lobby dashboard.
    /// UI is a presentation layer; Fusion State Authority remains authoritative.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MafiaOperationsDashboard : MonoBehaviour
    {
        private static readonly Color Ink = new Color(0.035f, 0.043f, 0.055f, 0.98f);
        private static readonly Color Panel = new Color(0.075f, 0.082f, 0.095f, 0.98f);
        private static readonly Color Gold = new Color(0.76f, 0.59f, 0.31f, 1f);
        private static readonly Color Ivory = new Color(0.91f, 0.89f, 0.83f, 1f);
        private static readonly Color Muted = new Color(0.58f, 0.60f, 0.63f, 1f);
        private static readonly Color Burgundy = new Color(0.31f, 0.075f, 0.11f, 1f);

        private Canvas canvas;
        private Text countText;
        private Text phaseText;
        private Text hintText;
        private Button readyButton;
        private Text readyButtonText;
        private Button startButton;
        private Text startButtonText;
        private readonly Text[] slotTexts = new Text[MafiaRoomSettings.MaximumPlayers];
        private readonly Image[] slotBackgrounds = new Image[MafiaRoomSettings.MaximumPlayers];
        private readonly Text[] slotSubtexts = new Text[MafiaRoomSettings.MaximumPlayers];
        private readonly List<MafiaPlayerNetworkObject> roster = new List<MafiaPlayerNetworkObject>();
        private MafiaFusionAuthority authority;
        private MafiaFusionRunnerBootstrap runnerBootstrap;
        private MafiaPlayerNetworkObject localPlayer;
        private float nextRefresh;

        private void Awake()
        {
            BuildCanvas();
            BuildDashboard();
            RefreshNetworkReferences();
            RefreshDashboard();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 0.35f;
            RefreshNetworkReferences();
            RefreshDashboard();
        }

        private void BuildCanvas()
        {
            var canvasObject = new GameObject("Syndicate Operations Dashboard Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 0.5f;
        }

        private void BuildDashboard()
        {
            var root = PanelObject("Dashboard Panel", canvas.transform, Ink);
            Stretch(root.rectTransform, 0.045f, 0.055f, 0.955f, 0.945f);

            var header = PanelObject("Header", root.transform, Panel);
            Anchor(header.rectTransform, 0.02f, 0.82f, 0.98f, 0.98f);
            AddText(header.transform, "THE SYNDICATE", 28, Gold, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.08f), new Vector2(0.58f, 0.92f));
            phaseText = AddText(header.transform, "OPERATIONS / PRIVATE LOBBY", 14, Muted, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.55f, 0.12f), new Vector2(0.97f, 0.88f));

            var rosterPanel = PanelObject("Player Network", root.transform, Panel);
            Anchor(rosterPanel.rectTransform, 0.02f, 0.20f, 0.98f, 0.79f);
            countText = AddText(rosterPanel.transform, "PLAYER NETWORK  •  0 / 16  •  MINIMUM 7", 16, Ivory, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.91f), new Vector2(0.97f, 0.99f));

            var grid = new GameObject("Sixteen Dossier Slots", typeof(RectTransform), typeof(GridLayoutGroup));
            grid.transform.SetParent(rosterPanel.transform, false);
            var gridRect = grid.GetComponent<RectTransform>();
            Anchor(gridRect, 0.025f, 0.055f, 0.975f, 0.885f);
            var layout = grid.GetComponent<GridLayoutGroup>();
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 4;
            layout.spacing = new Vector2(12f, 10f);
            layout.padding = new RectOffset(2, 2, 2, 2);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.cellSize = new Vector2(250f, 116f);

            for (int i = 0; i < MafiaRoomSettings.MaximumPlayers; i++)
            {
                var slot = PanelObject("Dossier Slot " + (i + 1).ToString("00"), grid.transform, new Color(0.10f, 0.105f, 0.115f, 1f));
                slotBackgrounds[i] = slot.GetComponent<Image>();
                slotTexts[i] = AddText(slot.transform, "DOSSIER  " + (i + 1).ToString("00"), 16, Gold, FontStyle.Bold, TextAnchor.MiddleLeft,
                    new Vector2(0.07f, 0.46f), new Vector2(0.93f, 0.88f));
                slotSubtexts[i] = AddText(slot.transform, "AVAILABLE / OPEN SEAT", 11, Muted, FontStyle.Normal, TextAnchor.MiddleLeft,
                    new Vector2(0.07f, 0.12f), new Vector2(0.93f, 0.48f));
            }

            var footer = PanelObject("Control Footer", root.transform, Panel);
            Anchor(footer.rectTransform, 0.02f, 0.025f, 0.98f, 0.17f);
            hintText = AddText(footer.transform, "Seven players required. Every connected player must be ready before launch.", 12, Muted, FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0.025f, 0.12f), new Vector2(0.58f, 0.88f));
            readyButton = CreateButton(footer.transform, "I'M READY", new Vector2(0.61f, 0.18f), new Vector2(0.78f, 0.82f), Gold);
            readyButtonText = readyButton.GetComponentInChildren<Text>();
            readyButton.onClick.AddListener(ToggleReady);
            startButton = CreateButton(footer.transform, "START OPERATION", new Vector2(0.80f, 0.18f), new Vector2(0.975f, 0.82f), Burgundy);
            startButtonText = startButton.GetComponentInChildren<Text>();
            startButton.onClick.AddListener(StartOperation);
        }

        private void RefreshNetworkReferences()
        {
            authority = FindObjectOfType<MafiaFusionAuthority>();
            runnerBootstrap = FindObjectOfType<MafiaFusionRunnerBootstrap>();
            roster.Clear();
            localPlayer = null;
#if PHOTON_FUSION
            var found = FindObjectsOfType<MafiaPlayerNetworkObject>();
            foreach (var player in found)
            {
                if (player == null) continue;
                roster.Add(player);
                if (player.HasInputAuthority) localPlayer = player;
            }
#endif
        }

        private void RefreshDashboard()
        {
            int ready = 0;
            for (int i = 0; i < MafiaRoomSettings.MaximumPlayers; i++)
            {
                MafiaPlayerNetworkObject player = null;
                for (int j = 0; j < roster.Count; j++)
                {
                    if (roster[j] != null && roster[j].PublicSeatIndex == i) { player = roster[j]; break; }
                }

                if (player == null)
                {
                    slotTexts[i].text = "DOSSIER  " + (i + 1).ToString("00");
                    slotSubtexts[i].text = "AVAILABLE / OPEN SEAT";
                    slotBackgrounds[i].color = new Color(0.10f, 0.105f, 0.115f, 1f);
                }
                else
                {
                    bool isReady = player.IsReady;
                    if (isReady) ready++;
                    slotTexts[i].text = "AGENT  " + player.PublicPlayerId.ToString("000");
                    slotSubtexts[i].text = (player.IsAlive ? "CONNECTED" : "DISCONNECTED") + (isReady ? "  /  READY" : "  /  NOT READY");
                    slotBackgrounds[i].color = isReady ? new Color(0.12f, 0.19f, 0.15f, 1f) : Burgundy;
                }
            }

            int roomCapacity = runnerBootstrap != null ? runnerBootstrap.MaxPlayers : MafiaRoomSettings.MaximumPlayers;
            countText.text = "PLAYER NETWORK  •  " + roster.Count + " / " + roomCapacity +
                "  •  READY " + ready + "  •  MINIMUM 7";
            bool inLobby = authority == null || authority.CurrentPhase == MafiaGamePhase.Lobby;
            canvas.enabled = inLobby;
            phaseText.text = authority == null ? "NETWORK / WAITING FOR SESSION" :
                "OPERATIONS / " + authority.CurrentPhase.ToString().ToUpperInvariant();
            bool isHost = authority != null && authority.Object != null && authority.Object.HasStateAuthority;
            bool canStart = isHost && roster.Count >= MafiaRoomSettings.MinimumPlayers && ready == roster.Count && inLobby;
            startButton.interactable = canStart;
            startButtonText.text = canStart ? "START OPERATION" : "WAIT FOR 7+ READY";
            readyButton.interactable = localPlayer != null && inLobby;
            readyButtonText.text = localPlayer == null ? "CONNECT TO READY" :
                (localPlayer.IsReady ? "CANCEL READY" : "I'M READY");
            hintText.text = !inLobby ? "Operation in progress. Lobby controls are locked." :
                roster.Count < MafiaRoomSettings.MinimumPlayers ? "Waiting for " + (MafiaRoomSettings.MinimumPlayers - roster.Count) + " more player(s). Minimum: 7." :
                ready < roster.Count ? "Waiting for " + (roster.Count - ready) + " player(s) to confirm readiness." :
                "All agents ready. Host may launch the operation.";
        }

        private void ToggleReady()
        {
#if PHOTON_FUSION
            if (authority != null && localPlayer != null && authority.CurrentPhase == MafiaGamePhase.Lobby)
                authority.RPC_SetReady(!localPlayer.IsReady);
#endif
        }

        private void StartOperation()
        {
#if PHOTON_FUSION
            if (authority != null && authority.Object != null && authority.Object.HasStateAuthority)
                authority.ServerStartMatch();
#endif
        }

        private static GameObject PanelObject(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text AddText(Transform parent, string value, int size, Color color, FontStyle style, TextAnchor anchor,
            Vector2 min, Vector2 max)
        {
            var go = new GameObject("Text - " + value, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            Anchor(rect, min.x, min.y, max.x, max.y);
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.fontStyle = style;
            text.color = color;
            text.alignment = anchor;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(Transform parent, string label, Vector2 min, Vector2 max, Color color)
        {
            var go = new GameObject("Button - " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            Anchor(go.GetComponent<RectTransform>(), min.x, min.y, max.x, max.y);
            go.GetComponent<Image>().color = color;
            var button = go.GetComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            var text = AddText(go.transform, label, 12, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 9;
            text.resizeTextMaxSize = 14;
            return button;
        }

        private static void Anchor(RectTransform rect, float minX, float minY, float maxX, float maxY)
        {
            rect.anchorMin = new Vector2(minX, minY);
            rect.anchorMax = new Vector2(maxX, maxY);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static void Stretch(RectTransform rect, float minX, float minY, float maxX, float maxY)
        {
            Anchor(rect, minX, minY, maxX, maxY);
        }
    }
}
#endif
