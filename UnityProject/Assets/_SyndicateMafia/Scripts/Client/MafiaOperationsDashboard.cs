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
        private GameObject homePanel;
        private GameObject lobbyPanel;
        private InputField roomInput;
        private Slider capacitySlider;
        private Text capacityText;
        private Text homeStatus;
        private Button createRoomButton;
        private Button joinRoomButton;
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
            BuildHomePanel();

            var root = PanelObject("Lobby Dashboard Panel", canvas.transform, Ink);
            lobbyPanel = root;
            Stretch(root.rectTransform, 0f, 0f, 1f, 1f);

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
            layout.cellSize = new Vector2(330f, 100f);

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
            if (authority == null)
            {
                canvas.enabled = true;
                homePanel.SetActive(true);
                lobbyPanel.SetActive(false);
                RefreshHome();
                return;
            }

            homePanel.SetActive(false);
            lobbyPanel.SetActive(true);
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
                    slotSubtexts[i].text = (player.IsAlive ? "CONNECTED" : "ELIMINATED") + (isReady ? "  /  READY" : "  /  NOT READY");
                    slotBackgrounds[i].color = isReady ? new Color(0.12f, 0.19f, 0.15f, 1f) : Burgundy;
                }
            }

            int roomCapacity = runnerBootstrap != null ? runnerBootstrap.MaxPlayers : MafiaRoomSettings.MaximumPlayers;
            countText.text = "PLAYER NETWORK  •  " + roster.Count + " / " + roomCapacity +
                "  •  READY " + ready + "  •  MINIMUM 7";
            bool inLobby = authority.CurrentPhase == MafiaGamePhase.Lobby;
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

        private void BuildHomePanel()
        {
            homePanel = PanelObject("Operations Home", canvas.transform, Ink);
            Stretch(homePanel.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f);

            var header = PanelObject("Home Header", homePanel.transform, Panel);
            Anchor(header.GetComponent<RectTransform>(), 0.06f, 0.79f, 0.94f, 0.96f);
            AddText(header.transform, "THE SYNDICATE", 32, Gold, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.38f), new Vector2(0.96f, 0.94f));
            AddText(header.transform, "PRIVATE NETWORK  /  OPERATIONS ACCESS", 13, Muted, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.04f, 0.08f), new Vector2(0.96f, 0.42f));

            var card = PanelObject("Room Access Card", homePanel.transform, Panel);
            Anchor(card.GetComponent<RectTransform>(), 0.23f, 0.19f, 0.77f, 0.76f);
            AddText(card.transform, "ESTABLISH A SECURE ROOM", 18, Ivory, FontStyle.Bold, TextAnchor.MiddleCenter,
                new Vector2(0.06f, 0.84f), new Vector2(0.94f, 0.97f));
            AddText(card.transform, "ROOM NAME / ACCESS CODE", 11, Muted, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.08f, 0.68f), new Vector2(0.92f, 0.79f));

            var inputObject = PanelObject("Room Name Input", card.transform, new Color(0.035f, 0.04f, 0.05f, 1f));
            Anchor(inputObject.GetComponent<RectTransform>(), 0.08f, 0.53f, 0.92f, 0.67f);
            roomInput = inputObject.AddComponent<InputField>();
            var inputText = AddText(inputObject.transform, "NOIR-1930", 17, Ivory, FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.05f), new Vector2(0.965f, 0.95f));
            var placeholder = AddText(inputObject.transform, "ENTER ROOM NAME", 15, Muted, FontStyle.Italic, TextAnchor.MiddleLeft,
                new Vector2(0.035f, 0.05f), new Vector2(0.965f, 0.95f));
            roomInput.targetGraphic = inputObject.GetComponent<Image>();
            roomInput.textComponent = inputText;
            roomInput.placeholder = placeholder;
            roomInput.text = "NOIR-1930";
            roomInput.characterLimit = 24;
            roomInput.lineType = InputField.LineType.SingleLine;

            AddText(card.transform, "ROOM CAPACITY", 11, Muted, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0.08f, 0.39f), new Vector2(0.52f, 0.50f));
            capacityText = AddText(card.transform, "16 PLAYERS", 13, Gold, FontStyle.Bold, TextAnchor.MiddleRight,
                new Vector2(0.52f, 0.39f), new Vector2(0.92f, 0.50f));
            var sliderObject = new GameObject("Capacity Slider", typeof(RectTransform), typeof(Slider));
            sliderObject.transform.SetParent(card.transform, false);
            Anchor(sliderObject.GetComponent<RectTransform>(), 0.08f, 0.29f, 0.92f, 0.38f);
            var track = PanelObject("Slider Track", sliderObject.transform, new Color(0.20f, 0.20f, 0.21f, 1f));
            Anchor(track.GetComponent<RectTransform>(), 0f, 0.40f, 1f, 0.60f);
            var handle = PanelObject("Slider Handle", sliderObject.transform, Gold);
            var handleRect = handle.GetComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0f, 0f);
            handleRect.anchorMax = new Vector2(0f, 1f);
            handleRect.sizeDelta = new Vector2(18f, 0f);
            var slider = sliderObject.GetComponent<Slider>();
            slider.minValue = MafiaRoomSettings.MinimumPlayers;
            slider.maxValue = MafiaRoomSettings.MaximumPlayers;
            slider.wholeNumbers = true;
            slider.value = MafiaRoomSettings.MaximumPlayers;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.handleRect = handleRect;
            slider.onValueChanged.AddListener(value => capacityText.text = Mathf.RoundToInt(value) + " PLAYERS");
            capacitySlider = slider;

            createRoomButton = CreateButton(card.transform, "CREATE ROOM", new Vector2(0.08f, 0.10f), new Vector2(0.49f, 0.24f), Burgundy);
            joinRoomButton = CreateButton(card.transform, "JOIN ROOM", new Vector2(0.51f, 0.10f), new Vector2(0.92f, 0.24f), Gold);
            createRoomButton.onClick.AddListener(CreateRoom);
            joinRoomButton.onClick.AddListener(JoinRoom);
            homeStatus = AddText(homePanel.transform, "WAITING FOR NETWORK INITIALIZATION", 12, Muted, FontStyle.Normal, TextAnchor.MiddleCenter,
                new Vector2(0.08f, 0.07f), new Vector2(0.92f, 0.14f));
            homePanel.SetActive(false);
        }

        private void RefreshHome()
        {
            bool available = runnerBootstrap != null && !runnerBootstrap.IsConnected && !runnerBootstrap.IsConnecting;
            createRoomButton.interactable = available;
            joinRoomButton.interactable = available;
            roomInput.interactable = available;
            capacitySlider.interactable = available;
            if (runnerBootstrap == null) homeStatus.text = "NETWORK BOOTSTRAP NOT FOUND IN THIS SCENE";
            else if (runnerBootstrap.IsConnected) homeStatus.text = "CONNECTED  /  WAITING FOR ROOM AUTHORITY";
            else homeStatus.text = runnerBootstrap.ConnectionStatus;
        }

        private void CreateRoom()
        {
            if (runnerBootstrap == null) return;
            runnerBootstrap.ConfigureRoom(roomInput.text, Mathf.RoundToInt(capacitySlider.value));
            runnerBootstrap.StartHost();
        }

        private void JoinRoom()
        {
            if (runnerBootstrap == null) return;
            runnerBootstrap.ConfigureRoom(roomInput.text, Mathf.RoundToInt(capacitySlider.value));
            runnerBootstrap.JoinRoom();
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
