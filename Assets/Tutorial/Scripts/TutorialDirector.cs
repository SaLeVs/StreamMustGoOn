using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Audience;
using Components;
using Missions;
using Missions.Donations;
using Missions.Puzzles;
using Monster;
using Network;
using Objects;
using Objects.PickupItems;
using Player;
using Player.Chat;
using ScriptableObjects;
using Systems;
using Ui;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Tutorial
{
    /// <summary>
    /// Conduz o tutorial do começo ao fim, falando pelo chat do jogo.
    ///
    /// <para>Quem ensina é a turma do chat: S4lev, camisolinha, aaaquerodormir e tutujooj (mesmos
    /// nomes da plateia do jogo). Os quatro se apresentam no começo; depois cada assunto é puxado por
    /// um deles, sorteado, que fala até o fim do assunto (dicas incluídas). Uma frase por mensagem,
    /// curta o bastante para o chat não encolher a fonte.</para>
    ///
    /// <para>As lições conferem a ação a todo quadro: o que o jogador já fez (até antes de pedirem)
    /// conta na hora, e a fala que ensina uma ação já feita é descartada. As falas de uma sala só
    /// começam quando o jogador entra nela, e a porta da próxima (<see cref="TutorialDoorGate"/>: luz
    /// vermelha que vira verde) só abre depois que a turma terminou de falar. Nada aqui imita um
    /// sistema: são as peças do jogo ligadas por fora, e nenhum script do jogo foi alterado.</para>
    /// </summary>
    public class TutorialDirector : MonoBehaviour
    {
        private const int TotalSteps = 12;

        // A turma que conduz o tutorial (nomes como aparecem no chat).
        private const string Dev = "S4lev";
        private const string Camis = "camisolinha";
        private const string Sono = "aaaquerodormir";
        private const string Tutu = "tutujooj";

        // Zonas (TutorialZone) e portões (TutorialDoorGate) que o gerador da cena cria com estes nomes.
        public const string ZoneWalkMark = "walk_mark";
        public const string ZoneRunEnd = "run_end";
        public const string ZoneCrouchBeam = "crouch_beam";
        public const string ZoneCrouchTable = "crouch_table";
        public const string ZoneDarkRoom = "dark_room";
        public const string ZoneDarkExit = "dark_exit";
        public const string ZoneDoorsAfter = "doors_after";
        public const string ZonePuzzleRoom = "puzzle_room";
        public const string ZoneStageRoom = "stage_room";
        public const string ZoneFugaStart = "fuga_start";
        public const string ZoneExit = "exit";
        public const string ZoneRunStart = "run_start";
        public const string ZoneCrouchRoom = "crouch_room";
        public const string ZoneItemsRoom = "items_room";
        public const string ZoneDoorsRoom = "doors_room";

        // Placas e rótulos de parede de cada lição: somem junto com as marcas de chão quando ela acaba.
        public const string SignMovement = "sign_1";
        public const string SignCrouch = "sign_2";
        public const string SignFlashlight = "sign_3";
        public const string SignChat = "sign_4";
        public const string SignItems = "sign_5";
        public const string SignDoors = "sign_6";
        public const string SignAudience = "sign_7";
        public const string SignPuzzle = "sign_8";
        public const string SignRecording = "sign_9";
        public const string SignLights = "sign_11";

        // Marcas de chão (TutorialFloorHint) que somem quando a etapa delas termina.
        public const string FloorHintBattery = "battery";
        public const string FloorHintRecordMark = "record_mark";

        // Altura (pixels de referência) do cartão de doação do jogo no topo da tela.
        private const float DonationCardHeight = 190f;

        public const string GateRun = "g_run";
        public const string GateCrouch = "g_crouch";
        public const string GateDark = "g_dark";
        public const string GateChat = "g_chat";
        public const string GateItems = "g_items";
        public const string GateDoors = "g_doors";
        public const string GatePuzzle = "g_puzzle";
        public const string GateStage = "g_stage";
        public const string GateFuga = "g_fuga";

        [Header("Tela")]
        [SerializeField] private TutorialHud hud;
        [SerializeField] private ViewerPopulationSO viewers;

        [Header("Lições")]
        [SerializeField] private TutorialButton hiddenButton;
        [SerializeField] private ItemPickable batteryPickable;
        [SerializeField] private GameObject blockedBox;
        [SerializeField] private Door lockedDoor;
        [SerializeField] private Door openDoor;
        [SerializeField] private GameObject[] audienceProps;
        [SerializeField] private PuzzleManagerBase puzzle;
        [SerializeField] private MissionOwnershipSelector puzzleSelector;
        [SerializeField] private DonationManager donationManager;
        [SerializeField] private DonationDefinition tutorialDonation;
        [SerializeField] private ElectricCircuit circuit;
        [SerializeField] private TutorialMonsterRemote monsterRemote;

        [Tooltip("Portas de enfeite (a saída de emergência do fim): ficam trancadas o tutorial inteiro.")]
        [SerializeField] private Door[] decorDoors;

        [Header("Fuga")]
        [Tooltip("Onde o monstro é solto quando o jogador entra no corredor da fuga.")]
        [SerializeField] private Transform monsterReleasePoint;

        [Tooltip("Para onde o jogador volta se o monstro pegar ele três vezes.")]
        [SerializeField] private Transform fugaRetryPoint;

        [Tooltip("Portas do corredor da fuga. Abrem quando a fuga começa, para o jogador fechar atrás de si.")]
        [SerializeField] private Door[] escapeDoors;

        [Header("Bateria no tutorial")]
        [Tooltip("No prefab a bateria tem máximo int.MaxValue (nunca acaba). No tutorial ela vira 0-100 para a barra mexer.")]
        [SerializeField] private int tutorialBatteryMax = 100;
        [SerializeField] private int tutorialBatteryDrainPerSecond = 1;
        [SerializeField] private float darkRoomBattery = 40f;

        [Header("Achados e perdidos")]
        [Tooltip("Placa do ACHADOS E PERDIDOS na sala de itens: a lição pede para o jogador olhar para ela.")]
        [SerializeField] private Transform lostAndFound;

        [Header("Ritmo do chat")]
        [SerializeField, Min(0.2f)] private float minLineSeconds = 3.6f;
        [SerializeField, Min(0f)] private float secondsPerCharacter = 0.085f;

        // ------------------------------------------------------------------ estado

        private GameObject _player;
        private PlayerState _state;
        private PlayerInventory _inventory;
        private PlayerInteractor _interactor;
        private AudienceContributor _contributor;
        private PlayerMissionHolder _missionHolder;
        private Health _health;
        private Flashlight _flashlight;
        private HudAnimationPanel _chatPanel;
        private HudAnimationPanel _missionPanel;
        private DonationUIController _donationUi;
        private float _bannerDrop;

        private bool _ready;
        private int _step;
        private string _stepTitle;
        private string _objective;
        private object[] _objectiveArguments;
        private int _batteryItemId = -1;
        private bool _holdAudience = true;
        private bool _finished;
        private int _hitsTaken;
        private bool _inFuga;

        // O que o jogador já fez, conferido a todo quadro desde o começo: ação feita antes de pedirem
        // também vale.
        private float _runSeconds;
        private float _crouchSeconds;
        private bool _crouched;
        private bool _flashlightUsed;
        private bool _chatHidden;
        private bool _puzzleStarted;
        private bool _missionPanelHidden;
        private bool _batteryPicked;
        private bool _batteryHeld;
        private bool _batteryUsed;
        private float _blockedHoverSeconds;
        private bool _blockedHovered;
        private bool _doorRattled;
        private bool _openDoorOpened;
        private bool _mainMissionReceived;
        private bool _mainMissionCompleted;
        private float _nextGateComment;

        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        // ------------------------------------------------------------------ fila de falas

        private readonly struct Line
        {
            public readonly string Who;
            public readonly Func<bool> Skip;

            private readonly string _key;
            private readonly object[] _arguments;

            public Line(string who, string key, Func<bool> skip, params object[] arguments)
            {
                Who = who;
                Skip = skip;
                _key = key;
                _arguments = arguments;
            }

            /// <summary>Lido só na hora de falar: a fila acompanha uma troca de idioma.</summary>
            public string Text => TutorialText.Get(_key, _arguments);
        }

        private static readonly string[] Teachers = { Dev, Camis, Sono, Tutu };

        /// <summary>Quem puxou o assunto atual (fala até o fim dele).</summary>
        private string _topic;

        private float _lastPostTime = -100f;

        private readonly List<Line> _speech = new();
        private ChatDirector _chatDirector;
        private float _nextLineTime;

        // ------------------------------------------------------------------ ciclo de vida

        private void OnEnable()
        {
            Door.OnDoorBlocked += Door_OnBlocked;
            Health.OnAnyHealthChanged += Health_OnAnyHealthChanged;
            MenuText.LanguageChanged += MenuText_OnLanguageChanged;
        }

        private void OnDisable()
        {
            Door.OnDoorBlocked -= Door_OnBlocked;
            Health.OnAnyHealthChanged -= Health_OnAnyHealthChanged;
            MenuText.LanguageChanged -= MenuText_OnLanguageChanged;

            if (_state != null) _state.OnRunEvent -= PlayerState_OnRunEvent;

            if (_missionHolder != null)
            {
                _missionHolder.OnMainMissionReceived -= MissionHolder_OnMainMissionReceived;
                _missionHolder.OnMainMissionCompleted -= MissionHolder_OnMainMissionCompleted;
            }

            TutorialChat.Forget();
        }

        private void Awake()
        {
            // As zonas lembram quem pisou nelas numa lista estática: uma partida nova começa do zero.
            TutorialZone.ForgetAll();
        }

        private void Start()
        {
            if (batteryPickable != null) _batteryItemId = batteryPickable.ItemId;

            // Armado desde o começo: quem achar o botão antes da hora já cumpriu a lição.
            if (hiddenButton != null) hiddenButton.IsArmed = true;

            StartCoroutine(Run());
        }

        private void Update()
        {
            MuteAudienceChat();

            if (!_ready) return;

            Track();
            Speak();
            FollowDonationCard();
        }

        private IEnumerator Run()
        {
            yield return WaitForWorld();

            StartCoroutine(HoldAudience());

            yield return Intro();
            yield return LessonMovement();
            yield return LessonCrouchLimit();
            yield return LessonFlashlight();
            yield return LessonChat();
            yield return LessonItems();
            yield return LessonDoors();
            yield return LessonAudience();
            yield return LessonPuzzle();
            yield return LessonRecording();
            yield return LessonDonation();
            yield return LessonLights();
            yield return LessonEscape();

            Finish();
        }

        /// <summary>Espera o host subir, o jogador nascer, o chat dele ligar e o monstro virar estátua.</summary>
        private IEnumerator WaitForWorld()
        {
            while (TutorialNetworkBootstrap.Instance == null || !TutorialNetworkBootstrap.Instance.IsReady) yield return null;

            _player = TutorialNetworkBootstrap.Instance.LocalPlayer;

            while (!TutorialChat.IsReady) yield return null;

            _state = _player.GetComponent<PlayerState>();
            _inventory = _player.GetComponent<PlayerInventory>();
            _interactor = _player.GetComponent<PlayerInteractor>();
            _contributor = _player.GetComponent<AudienceContributor>();
            _missionHolder = _player.GetComponent<PlayerMissionHolder>();
            _health = _player.GetComponent<Health>();
            _flashlight = _player.GetComponentInChildren<Flashlight>(true);

            ChatManager chat = _player.GetComponentInChildren<ChatManager>(true);
            _chatPanel = chat != null ? chat.GetComponent<HudAnimationPanel>() : null;

            // Sem conversa de fundo da plateia: o chat do tutorial é só de quem ensina.
            _chatDirector = chat != null ? chat.GetComponent<ChatDirector>() : null;
            if (_chatDirector != null) SetField(_chatDirector, "ambientEnabled", false);

            PlayerMissionHolderUi missionUi = _player.GetComponentInChildren<PlayerMissionHolderUi>(true);
            _missionPanel = missionUi != null ? missionUi.GetComponent<HudAnimationPanel>() : null;
            _donationUi = _player.GetComponentInChildren<DonationUIController>(true);

            _state.OnRunEvent += PlayerState_OnRunEvent;
            _missionHolder.OnMainMissionReceived += MissionHolder_OnMainMissionReceived;
            _missionHolder.OnMainMissionCompleted += MissionHolder_OnMainMissionCompleted;

            while (monsterRemote != null && !monsterRemote.IsReady) yield return null;

            PrepareBattery();
            RefreshMarkerLabels();

            TutorialDoorGate.LockAll();
            if (lockedDoor != null) lockedDoor.CloseAndLock(1000000f);

            if (decorDoors != null)
            {
                foreach (Door door in decorDoors)
                {
                    if (door != null) door.CloseAndLock(1000000f);
                }
            }

            // Uns segundos para o jogador olhar o cenário antes da primeira mensagem.
            _nextLineTime = Time.time + 3f;
            _ready = true;
        }

        /// <summary>
        /// Confere a todo quadro o que o jogador fez. As lições só leem estas marcas (ou o estado do
        /// jogo direto), então nada depende de o jogador agir depois da fala certa.
        /// </summary>
        private void Track()
        {
            if (_state != null)
            {
                _crouchSeconds = _state.IsCrouching ? _crouchSeconds + Time.deltaTime : 0f;
                if (_crouchSeconds >= 0.35f) _crouched = true;
            }

            if (IsFlashlightOn()) _flashlightUsed = true;
            if (_chatPanel != null && !_chatPanel.IsVisible) _chatHidden = true;
            if (_puzzleStarted && _missionPanel != null && !_missionPanel.IsVisible) _missionPanelHidden = true;

            bool hasBattery = HasBatteryInInventory();
            if (hasBattery) _batteryPicked = true;
            if (IsHoldingBattery()) _batteryHeld = true;
            if (_batteryPicked && !hasBattery) _batteryUsed = true;

            _blockedHoverSeconds = IsHoveringBlockedBox() ? _blockedHoverSeconds + Time.deltaTime : 0f;
            if (_blockedHoverSeconds >= 0.3f) _blockedHovered = true;

            if (openDoor != null && !openDoor.IsClosed) _openDoorOpened = true;
        }

        // ------------------------------------------------------------------ lições

        /// <summary>Os quatro se apresentam e pedem atenção ao chat. Só aqui falam todos de uma vez.</summary>
        private IEnumerator Intro()
        {
            Step(1, "TitleMovement", "ObjectiveReadChatRight");

            SayAs(Dev, "IntroDev");
            SayAs(Camis, "IntroCamis");
            SayAs(Sono, "IntroSono");
            SayAs(Tutu, "IntroTutu");

            NewTopic();
            Say("IntroTeach");
            Say("IntroAttention");
            Say("IntroTips");
            Say("IntroTask");

            yield return WaitSpeech();
        }

        private IEnumerator LessonMovement()
        {
            Func<bool> walked = () => TutorialZone.WasEntered(ZoneWalkMark);
            Func<bool> ran = () => TutorialZone.WasEntered(ZoneRunEnd) && _runSeconds >= 1.2f;

            Step(1, "TitleMovement", "MoveObjective");

            NewTopic();
            Teach(walked, "MoveWalk");
            Teach(walked, "MoveToMark");

            yield return WaitFor(walked, 14f,
                "MoveHintMiddle",
                "MoveHintForward");

            TutorialFloorHint.Hide(ZoneWalkMark);

            Say("MoveDone");
            Say("MoveDoorLight");
            Say("MoveDoorRed");
            Say("MoveDoorGreen");
            Say("MoveDoorChat");
            Say("MoveReadCalmly");

            yield return OpenNext(GateRun);
            yield return EnterRoom(ZoneRunStart);

            SetObjective("RunObjective");

            NewTopic();
            Teach(ran, "RunHold");
            Teach(ran, "RunToEnd");

            yield return WaitFor(ran, 18f,
                "RunHintKeys",
                "RunHintTape",
                "RunHintWalked");

            TutorialFloorHint.Hide(ZoneRunEnd);

            Say("RunFast");
            Say("RunNoise");
            Say("RunMonsterHears");

            TutorialFloorHint.Hide(SignMovement);
            yield return OpenNext(GateCrouch);
        }

        private IEnumerator LessonCrouchLimit()
        {
            Func<bool> crouched = () => _crouched;
            Func<bool> underDuct = () => TutorialZone.WasEntered(ZoneCrouchBeam) || TutorialZone.WasEntered(ZoneCrouchTable);
            Func<bool> underTable = () => TutorialZone.WasEntered(ZoneCrouchTable);

            yield return EnterRoom(ZoneCrouchRoom);

            Step(2, "TitleCrouch", "CrouchObjective");

            NewTopic();
            Teach(crouched, "CrouchHold");

            yield return WaitFor(crouched, 12f,
                "CrouchHintHold");

            Say("CrouchSlow");
            Say("CrouchQuiet");

            SetObjective("CrouchDuctObjective");
            Teach(underDuct, "CrouchDuctStanding");
            Teach(underDuct, "CrouchDuctUnder");

            yield return WaitFor(underDuct, 15f,
                "CrouchDuctHintHold",
                "CrouchDuctHintBefore");

            SetObjective("CrouchTableObjective");
            Teach(underTable, "CrouchTableLower");
            Teach(underTable, "CrouchTableOnly");

            yield return WaitFor(underTable, 15f,
                "CrouchTableHint");

            Say("CrouchHat");
            Say("CrouchLimit");
            Say("CrouchGrate");

            TutorialFloorHint.Hide(SignCrouch);
            yield return OpenNext(GateDark);
        }

        private IEnumerator LessonFlashlight()
        {
            Func<bool> lit = () => _flashlightUsed;
            Func<bool> out_ = () => TutorialZone.WasEntered(ZoneDarkExit);

            yield return EnterRoom(ZoneDarkRoom);

            Step(3, "TitleFlashlight", "FlashlightObjective");
            SetBattery(darkRoomBattery);

            NewTopic();
            Say("FlashlightDark");
            Teach(lit, "FlashlightPress");

            yield return WaitFor(lit, 10f,
                "FlashlightHintKey",
                "FlashlightHintOn");

            Say("FlashlightBar");
            Say("FlashlightDrain");
            Say("FlashlightTurnOff");

            yield return OpenNext(GateChat);

            SetObjective("FlashlightExitObjective");
            Teach(out_, "FlashlightExit");
            Teach(out_, "FlashlightExitGreen");

            yield return WaitFor(() =>
                {
                    // Sem pilha aqui o jogador ficaria preso no escuro: a lição é achar a porta, não economizar.
                    if (GetBattery() < 8f) SetBattery(20f);
                    return out_();
                }, 25f,
                "FlashlightExitHintBack",
                "FlashlightExitHintRight");

            TutorialFloorHint.Hide(SignFlashlight);
        }

        private IEnumerator LessonChat()
        {
            Func<bool> hidden = () => _chatHidden;
            Func<bool> shown = () => _chatPanel == null || _chatPanel.IsVisible;
            Func<bool> pressed = () => hiddenButton == null || hiddenButton.IsPressed;

            // A zona da entrada desta sala é a saída da sala escura (a lição anterior já esperou por ela).
            Step(4, "TitleChat", "ObjectiveReadChat");

            NewTopic();
            Say("ChatHere");
            Say("ChatReacts");

            if (_chatPanel != null)
            {
                SetObjective("ChatHideObjective");
                Teach(hidden, "ChatHide");

                yield return WaitFor(hidden, 10f, "ChatHintKey");

                SetObjective("ChatShowObjective");

                // Com o chat fechado a linha fica esperando no painel.
                Teach(shown, "ChatShow");

                yield return WaitFor(shown, 8f, "ChatShowHint");

                Say("ChatBack");
            }

            SetObjective("ButtonObjective");

            NewTopic();
            Teach(pressed, "ButtonHidden");
            Teach(pressed, "ButtonOpens");

            yield return WaitFor(pressed, 10f, 9f,
                "ButtonHintBehind",
                "ButtonHintLocker",
                "ButtonHintCorner",
                "ButtonHintPress");

            Say("ButtonDone");
            Say("ButtonSomeoneKnows");

            TutorialFloorHint.Hide(SignChat);
            yield return OpenNext(GateItems);
        }

        private IEnumerator LessonItems()
        {
            Func<bool> picked = () => _batteryPicked;
            Func<bool> held = () => _batteryHeld || _batteryUsed;
            Func<bool> used = () => _batteryUsed;
            Func<bool> hovered = () => _blockedHovered;

            yield return EnterRoom(ZoneItemsRoom);

            Step(5, "TitleItems", "ItemsObjective");

            NewTopic();
            Teach(picked, "ItemsBattery");
            Teach(picked, "ItemsPick");

            yield return WaitFor(picked, 14f,
                "ItemsPickHintAim",
                "ItemsPickHintOutline");

            TutorialFloorHint.Hide(FloorHintBattery);

            SetObjective("ItemsHoldObjective", TutorialKeys.Highlight(BatterySlotKey()));
            Teach(held, "ItemsInInventory");
            Teach(held, "ItemsSlots");
            Teach(held, "ItemsHold", TutorialKeys.Highlight(BatterySlotKey()));

            yield return WaitFor(held, 10f, "ItemsHoldHint");

            SetObjective("ItemsUseObjective");
            Teach(used, "ItemsUse");
            Teach(used, "ItemsRecharge");

            // A pilha sai do inventário quando é usada.
            yield return WaitFor(used, 10f, "ItemsUseHint");

            Say("ItemsFull");

            SetObjective("BlockedObjective");

            NewTopic();
            Teach(hovered, "BlockedNotAll");
            Teach(hovered, "BlockedAim");

            yield return WaitFor(hovered, 12f,
                "BlockedHintBeside",
                "BlockedHintOnlyAim");

            Say("BlockedRed");
            Say("BlockedLabel");
            Say("BlockedMission");
            Say("BlockedOwner");

            yield return LessonLostAndFound();

            TutorialFloorHint.Hide(SignItems);
            yield return OpenNext(GateDoors);
        }

        /// <summary>
        /// Dentro da lição de itens: a estante do ACHADOS E PERDIDOS. Na partida, quem morre deixa
        /// os itens (e os disquetes) nela, e qualquer um pode buscar (PlayerDropper + LostItemsSpawn).
        /// </summary>
        private IEnumerator LessonLostAndFound()
        {
            Func<bool> looked = IsLookingAtLostAndFound;

            SetObjective("LostObjective");

            NewTopic();
            Teach(looked, "LostSeen");

            yield return WaitFor(looked, 10f,
                "LostHintWall",
                "LostHintDoor");

            Say("LostName");
            Say("LostDead");
            Say("LostFloppy");
            Say("LostAnyone");
        }

        /// <summary>A placa está no meio da tela, a menos de 9 m (sem placa na cena, passa direto).</summary>
        private bool IsLookingAtLostAndFound()
        {
            if (lostAndFound == null) return true;

            Camera view = Camera.main;
            if (view == null) return true;

            Vector3 toSign = lostAndFound.position - view.transform.position;
            return toSign.magnitude < 9f && Vector3.Dot(view.transform.forward, toSign.normalized) > 0.94f;
        }

        private IEnumerator LessonDoors()
        {
            Func<bool> passed = () => TutorialZone.WasEntered(ZoneDoorsAfter);
            Func<bool> rattled = () => _doorRattled || passed();
            Func<bool> opened = () => _openDoorOpened || passed();
            Func<bool> closedBehind = () => passed() && TutorialZone.IsInside(ZoneDoorsAfter) && (openDoor == null || openDoor.IsClosed);

            yield return EnterRoom(ZoneDoorsRoom);

            Step(6, "TitleDoors", "DoorsObjective");

            NewTopic();
            Teach(rattled, "DoorsOpen");
            Teach(rattled, "DoorsTryLeft");

            yield return WaitFor(rattled, 15f, "DoorsLeftHint");

            Say("DoorsRattle");
            Say("DoorsMonsterHolds");

            SetObjective("DoorsRightObjective");
            Teach(opened, "DoorsTryRight");

            yield return WaitFor(opened, 12f, "DoorsRightHint");

            SetObjective("DoorsCloseObjective");
            Teach(closedBehind, "DoorsGoThrough");
            Teach(closedBehind, "DoorsCloseBehind");

            yield return WaitFor(closedBehind, 14f,
                "DoorsCloseHintTurn",
                "DoorsCloseHint");

            Say("DoorsClosedHelps");
            Say("DoorsMonsterForces");

            yield return WaitSpeech();
            TutorialFloorHint.Hide(SignDoors);
        }

        /// <summary>
        /// Até a lição de audiência, a live tem uma plateia estável: sem ela a audiência cai sozinha
        /// (é a regra do jogo para quem não mostra nada) e o chat de fundo emudece justo nas lições
        /// em que o jogador ainda não sabe gravar. A partir da lição de audiência, vale a regra real.
        /// </summary>
        private IEnumerator HoldAudience()
        {
            AudienceManager audience = null;
            float waited = 0f;

            while (audience == null && waited < 10f)
            {
                audience = AudienceManager.Instance;
                waited += Time.deltaTime;
                yield return null;
            }

            if (audience == null) yield break;

            if (audience.CurrentAudience < 140f) audience.SubmitGain(140f - audience.CurrentAudience);

            while (_holdAudience)
            {
                audience.SubmitPresence();
                yield return new WaitForSeconds(1f);
            }
        }

        private IEnumerator LessonAudience()
        {
            Func<bool> one = () => RegisteredProps() >= 1;
            Func<bool> two = () => RegisteredProps() >= 2;

            // A sala da audiência é a de trás da porta da direita: a lição de portas já terminou nela.
            _holdAudience = false;

            Step(7, "TitleAudience", "AudienceObjective");

            NewTopic();
            Teach(one, "AudienceEyes");
            Teach(one, "AudienceWants");
            Teach(one, "AudienceLook");

            yield return WaitFor(one, 18f,
                "AudienceHintClose",
                "AudienceHintCenter");

            Say("AudienceRed");
            Say("AudienceCounted");

            SetObjective("AudienceMoreObjective");
            Teach(two, "AudienceMore");

            yield return WaitFor(two, 18f, "AudienceMoreHint");

            Say("AudienceExit");

            TutorialFloorHint.Hide(SignAudience);
            yield return OpenNext(GatePuzzle);
        }

        private IEnumerator LessonPuzzle()
        {
            Func<bool> solved = () => puzzle == null || puzzle.IsComplete;
            Func<bool> panelHidden = () => _missionPanelHidden || solved();
            Func<bool> panelShown = () => _missionPanel == null || _missionPanel.IsVisible || solved();

            yield return EnterRoom(ZonePuzzleRoom);

            Step(8, "TitlePuzzle", "PuzzleObjective");

            StartPuzzle();

            NewTopic();
            Say("PuzzleArrived");
            Say("PuzzlePanel");
            Say("PuzzleTitleSays");
            Say("PuzzleHintSays");

            if (_missionPanel != null)
            {
                SetObjective("PuzzlePanelObjective");
                Teach(panelHidden, "PuzzlePanelHide");

                yield return WaitFor(panelHidden, 10f, "PuzzlePanelHintKey");

                Teach(panelShown, "PuzzlePanelShow");

                yield return WaitFor(panelShown, 8f, "PuzzlePanelShowHint");
            }

            string title = puzzleSelector != null && puzzleSelector.Mission != null ? puzzleSelector.Mission.LocalizedName : GameText.Get("MissionPipesName");

            UpdatePuzzleObjective();

            Teach(solved, "PuzzleMission", title);
            Teach(solved, "PuzzleCrooked");
            Teach(solved, "PuzzleWall");
            Teach(solved, "PuzzleTurn");
            Teach(solved, "PuzzleTurnStep");

            yield return WaitFor(() =>
                {
                    UpdatePuzzleObjective();
                    return solved();
                }, 25f, 25f,
                "PuzzleHintStart",
                "PuzzleHintFollow",
                "PuzzleHintCount",
                "PuzzleHintLoose");

            Say("PuzzleDone");
            Say("PuzzleGone");

            TutorialFloorHint.Hide(SignPuzzle);
        }

        private IEnumerator LessonRecording()
        {
            Func<bool> recorded = () => _mainMissionCompleted;

            Step(9, "TitleRecording", "RecordObjective");

            // A missão principal nasce do MissionManager quando as missões pessoais acabam. Em geral
            // chega no mesmo quadro; o prazo é só para o caso de algo no jogo mudar.
            float waited = 0f;

            while (!_mainMissionReceived && waited < 4f)
            {
                waited += Time.deltaTime;
                yield return null;
            }

            if (!_mainMissionReceived)
            {
                Debug.LogWarning("Tutorial: a missão principal não chegou pelo MissionManager; o tutorial a entrega direto.");
                RevealMainMissionFallback();
            }

            NewTopic();
            Teach(recorded, "RecordArrived");
            Teach(recorded, "RecordMonster");
            Teach(recorded, "RecordNextRoom");

            yield return OpenNext(GateStage);
            yield return EnterRoom(ZoneStageRoom);

            SetObjective("RecordStageObjective");

            Say("RecordFrozen");
            Say("RecordOnlyHere");
            Teach(recorded, "RecordMark");
            Teach(recorded, "RecordX");
            Teach(recorded, "RecordFromThere");

            yield return WaitFor(recorded, 25f,
                "RecordHintCenter",
                "RecordHintDistance",
                "RecordHintBoth");

            StopMainMissionRecorder();
            TutorialFloorHint.Hide(FloorHintRecordMark);

            Say("RecordDone");
            Say("RecordComplete");
            Say("RecordExit");

            yield return WaitSpeech();
            TutorialFloorHint.Hide(SignRecording);
        }

        private IEnumerator LessonDonation()
        {
            Step(10, "TitleDonation", "DonationObjective");

            bool spawned = SpawnTutorialDonation();

            NewTopic();
            Say("DonationArrived");

            if (!spawned)
            {
                Say("DonationMissing");
                yield return WaitSpeech();
                yield break;
            }

            Say("DonationCard");

            SetObjective("DonationDoObjective");

            Teach(IsDonationComplete, "DonationAsks");
            Teach(IsDonationComplete, "DonationRecord");
            Teach(IsDonationComplete, "DonationBar");

            yield return WaitFor(IsDonationComplete, 20f,
                "DonationHintCamera",
                "DonationHintBar");

            Say("DonationDone");
            Say("DonationLater");
            Say("DonationShout");
            Say("DonationMic");

            yield return WaitSpeech();
        }

        private IEnumerator LessonLights()
        {
            Func<bool> fixedLights = () => !IsLightsOut();

            Step(11, "TitleLights", "LightsObjective");

            SetLightsOut(true);

            NewTopic();
            Say("LightsOut");
            Teach(fixedLights, "LightsMonster");
            Teach(fixedLights, "LightsFlashlight");
            Teach(fixedLights, "LightsFind");
            Teach(fixedLights, "LightsBox");

            yield return WaitFor(fixedLights, 18f,
                "LightsHintWall",
                "LightsHintUse");

            Say("LightsBack");
            Say("LightsMoves");

            yield return WaitSpeech();
            TutorialFloorHint.Hide(SignLights);
        }

        private IEnumerator LessonEscape()
        {
            Func<bool> started = () => TutorialZone.WasEntered(ZoneFugaStart);
            Func<bool> escaped = () => TutorialZone.WasEntered(ZoneExit);

            Step(12, "TitleEscape", "ObjectiveReadChat");

            NewTopic();
            Say("EscapeLast");
            Say("EscapeLoose");
            Say("EscapeSight");
            Say("EscapeNoise");
            Say("EscapeDoor");
            Say("EscapeWakes");
            Say("EscapeRun");

            yield return WaitSpeech();

            OpenEscapeDoors();
            TutorialDoorGate.Open(GateFuga);

            SetObjective("EscapeDoorObjective");

            yield return WaitFor(started, 12f, "EscapeHintGreen");

            ReleaseMonster();
            _inFuga = true;
            _hitsTaken = 0;

            SetObjective("EscapeRunObjective");

            float nudge = 0f;

            yield return WaitFor(() =>
                {
                    nudge += Time.deltaTime;

                    // O monstro perde o rastro em curva fechada: um barulho no jogador mantém a perseguição.
                    if (nudge >= 2.5f)
                    {
                        nudge = 0f;
                        KeepMonsterOnTrail();
                    }

                    return escaped();
                }, 20f, 15f,
                "EscapeHintHallway",
                "EscapeHintSigns");

            _inFuga = false;

            if (monsterRemote != null) monsterRemote.SetPaused(true);
        }

        private void Finish()
        {
            _finished = true;
            TutorialFloorHint.Hide(ZoneExit);

            SetObjective("EndObjective");

            string host = NewTopic();
            Say("EndSurvived");
            Say("EndComplete");
            Say("EndPause");

            // Despedida: os outros três também falam.
            string[] goodbyes = { "EndByeStream", "EndByeLuck", "EndByeBye" };
            int next = 0;

            foreach (string teacher in Teachers)
            {
                if (teacher != host && next < goodbyes.Length) SayAs(teacher, goodbyes[next++]);
            }

            if (_state != null) _state.SetInputLocked(Interfaces.InputLockReason.EndGame, true);

            ShowEndCard();
        }

        private void ShowEndCard()
        {
            if (hud == null) return;

            hud.ShowEndCard(
                TutorialText.Get("EndObjective"),
                TutorialText.Get("EndBody"),
                TutorialText.Get("EndMenu"), ReturnToMenu,
                TutorialText.Get("EndAgain"), Restart);
        }

        /// <summary>
        /// Fecha a sala: espera a turma terminar de falar (o jogador não sai da sala sem ver tudo o
        /// que era dela) e só então abre a porta da próxima.
        /// </summary>
        private IEnumerator OpenNext(string gate)
        {
            // O jogador já fez a tarefa e a porta ainda está vermelha: a faixa diz o porquê.
            if (_speech.Count > 0 || Time.time < _nextLineTime)
            {
                SetObjective("ObjectiveWaitChat");
            }

            yield return WaitSpeech();
            TutorialDoorGate.Open(gate);
        }

        /// <summary>
        /// Espera o jogador entrar na sala da próxima lição. Nada da sala nova é dito antes: as falas
        /// dela começam quando ele chega.
        /// </summary>
        private IEnumerator EnterRoom(string zone)
        {
            if (TutorialZone.WasEntered(zone)) yield break;

            SetObjective("ObjectiveNextRoom");

            while (!TutorialZone.WasEntered(zone)) yield return null;
        }

        // ------------------------------------------------------------------ ações

        private void PrepareBattery()
        {
            if (_flashlight == null) return;

            SetField(_flashlight, "batteryPercentMax", tutorialBatteryMax);
            SetField(_flashlight, "batteryPercentDecreasePerSecond", tutorialBatteryDrainPerSecond);
            SetBattery(tutorialBatteryMax);
        }

        private void SetBattery(float value)
        {
            if (_flashlight == null) return;

            if (GetField(_flashlight, "_currentBattery") is NetworkVariable<float> battery)
            {
                battery.Value = Mathf.Clamp(value, 0f, tutorialBatteryMax);
            }

            SetField(_flashlight, "_batteryDead", value <= 0f);
        }

        private float GetBattery()
        {
            return _flashlight != null && GetField(_flashlight, "_currentBattery") is NetworkVariable<float> battery
                ? battery.Value
                : 0f;
        }

        private bool IsFlashlightOn()
        {
            return _flashlight != null && GetField(_flashlight, "_isFlashlightOn") is NetworkVariable<bool> on && on.Value;
        }

        private bool HasBatteryInInventory() => BatterySlot() >= 0;

        private int BatterySlot()
        {
            if (_inventory == null || _batteryItemId < 0) return -1;

            for (int i = 0; i < _inventory.MaxInventorySize; i++)
            {
                if (_inventory.GetItemInSlot(i) == _batteryItemId) return i;
            }

            return -1;
        }

        private string BatterySlotKey()
        {
            int slot = BatterySlot();
            return slot >= 0 ? (slot + 1).ToString() : TutorialKeys.Slot1;
        }

        private bool IsHoldingBattery()
        {
            int slot = BatterySlot();
            return slot >= 0 && _inventory.CurrentSelectedSlot == slot + 1;
        }

        private bool IsHoveringBlockedBox()
        {
            if (_interactor == null || blockedBox == null) return false;
            if (!_interactor.IsHoveredBlocked) return false;

            return _interactor.HoveredInteractable is Component hovered && hovered != null && hovered.transform.IsChildOf(blockedBox.transform);
        }

        private int RegisteredProps()
        {
            if (_contributor == null || audienceProps == null) return 0;

            int count = 0;

            foreach (GameObject prop in audienceProps)
            {
                if (prop != null && _contributor.HasBeenSeen(prop)) count++;
            }

            return count;
        }

        private void StartPuzzle()
        {
            if (puzzle == null || puzzleSelector == null) return;

            ulong local = NetworkManager.Singleton.LocalClientId;

            puzzleSelector.AssignOwner(local);
            puzzle.RequestSpawn();

            if (puzzleSelector.Mission != null) _missionHolder.ReceivePersonalMission(puzzleSelector.Mission);

            _puzzleStarted = true;

            RefreshMarkerLabels();
        }

        /// <summary>
        /// Rótulo ao lado da tecla, no idioma do jogador. Os prefabs do cano e do quadro de luz vêm com
        /// o padrão do marcador ("Pegar"). Só nas peças desta cena, já instanciadas: os prefabs do jogo
        /// ficam como estão.
        /// </summary>
        private void RefreshMarkerLabels()
        {
            SetMarkerLabel(circuit, "LabelRestore");

            foreach (PipeTotem pipe in FindObjectsByType<PipeTotem>(FindObjectsSortMode.None)) SetMarkerLabel(pipe, "LabelTurn");
        }

        private static void SetMarkerLabel(Component target, string key)
        {
            if (target == null) return;

            string label = TutorialText.Get(key);

            foreach (InteractionMarker marker in target.GetComponentsInChildren<InteractionMarker>(true)) SetField(marker, "actionLabel", label);
        }

        private void UpdatePuzzleObjective()
        {
            if (puzzle == null) return;

            int total = 0;
            int correct = 0;

            foreach (PipeTotem pipe in FindObjectsByType<PipeTotem>(FindObjectsSortMode.None))
            {
                if (!pipe.IsSpawned) continue;

                total++;
                if (pipe.IsCorrect) correct++;
            }

            SetObjective("PuzzlePipesObjective", correct, Mathf.Max(total, 1));
        }

        private void RevealMainMissionFallback()
        {
            MissionManager manager = FindFirstObjectByType<MissionManager>();
            if (manager == null || manager.CurrentContract == null || manager.CurrentContract.mainMission == null) return;

            GameObject prefab = manager.CurrentContract.mainMissionPrefab;

            if (prefab != null)
            {
                GameObject mission = Instantiate(prefab);
                if (mission.TryGetComponent(out NetworkObject networkObject)) networkObject.Spawn();
                if (mission.TryGetComponent(out MainMission main)) main.StartMission();
            }

            _missionHolder.ReceiveMainMission(manager.CurrentContract.mainMission);
        }

        /// <summary>
        /// O MissionsRecorder confere a cada meio segundo para sempre, mesmo depois de completo, e
        /// manda o RPC de novo a cada vez. No tutorial, terminou, sai de cena.
        /// </summary>
        private static void StopMainMissionRecorder()
        {
            foreach (MissionsRecorder recorder in FindObjectsByType<MissionsRecorder>(FindObjectsSortMode.None))
            {
                if (recorder.NetworkObject != null && recorder.NetworkObject.IsSpawned) recorder.NetworkObject.Despawn();
            }
        }

        private bool SpawnTutorialDonation()
        {
            if (donationManager == null || tutorialDonation == null || _state == null) return false;

            MethodInfo spawn = typeof(DonationManager).GetMethod("SpawnDonation", Private);

            if (spawn == null)
            {
                Debug.LogWarning("Tutorial: DonationManager.SpawnDonation não foi encontrado por reflexão.");
                return false;
            }

            // O pedido no idioma do jogador, numa cópia: o asset do projeto fica como está.
            DonationDefinition donation = Instantiate(tutorialDonation);
            donation.message = TutorialText.Get("DonationMessage");

            spawn.Invoke(donationManager, new object[] { donation, _state });
            return true;
        }

        private bool IsDonationComplete()
        {
            if (donationManager == null || tutorialDonation == null) return true;

            foreach (DonationNetworkState state in donationManager.NetworkStates)
            {
                if (state.DonationId.ToString() != tutorialDonation.donationId) continue;

                if (state.State == DonationState.Completed) return true;

                if (state.State == DonationState.Expired)
                {
                    // Não deveria acontecer (a doação do tutorial não expira), mas se acontecer manda outra.
                    SpawnTutorialDonation();
                    return false;
                }
            }

            return false;
        }

        private MonsterSabotage Sabotage => monsterRemote != null && monsterRemote.Monster != null ? monsterRemote.Monster.MonsterSabotage : null;

        private void SetLightsOut(bool lightsOut)
        {
            MonsterSabotage sabotage = Sabotage;
            if (sabotage == null) return;

            if (GetField(sabotage, "_lightsOut") is NetworkVariable<bool> flag) flag.Value = lightsOut;
        }

        private bool IsLightsOut()
        {
            MonsterSabotage sabotage = Sabotage;
            return sabotage != null && sabotage.LightsOut;
        }

        /// <summary>
        /// Abre as portas da fuga para longe de quem vem do palco. É o mesmo caminho que o monstro usa
        /// ao forçar (a única abertura pública da porta): segura a porta uns segundos, e por isso
        /// acontece bem antes de o jogador chegar nela.
        /// </summary>
        private void OpenEscapeDoors()
        {
            if (escapeDoors == null) return;

            Vector3 from = monsterReleasePoint != null ? monsterReleasePoint.position : transform.position;

            foreach (Door door in escapeDoors)
            {
                if (door != null && door.IsClosed) door.ForceOpenFrom(from);
            }
        }

        private void ReleaseMonster()
        {
            if (monsterRemote == null || _player == null) return;

            Vector3 from = monsterReleasePoint != null ? monsterReleasePoint.position : monsterRemote.Monster.transform.position;
            monsterRemote.Hunt(from, _player.transform.position);
        }

        private void KeepMonsterOnTrail()
        {
            if (monsterRemote == null || monsterRemote.Monster == null || _player == null) return;
            if (monsterRemote.IsPaused || monsterRemote.Monster.IsHunting) return;

            Components.Perception.NoiseBus.Report(_player.transform.position, 40f, Components.Perception.NoiseType.Footstep, _player.transform);
        }

        private void ReturnToMenu()
        {
            if (hud != null) hud.HideEndCard();

            PauseMenuUi pause = _player != null ? _player.GetComponentInChildren<PauseMenuUi>(true) : null;

            if (pause != null)
            {
                pause.ReturnToMainMenu();
                return;
            }

            SceneManager.LoadScene("MainMenu");
        }

        private async void Restart()
        {
            if (hud != null) hud.HideEndCard();

            string scene = gameObject.scene.name;

            HostSingleton.instance?.gameManager?.Dispose();
            await NetworkSession.EnsureStoppedAsync();

            SceneManager.LoadScene(scene);
        }

        // ------------------------------------------------------------------ eventos

        private void PlayerState_OnRunEvent(bool isRunning)
        {
            if (isRunning) _runSeconds += Time.deltaTime;
        }

        private void MissionHolder_OnMainMissionReceived(MissionSO mission) => _mainMissionReceived = true;

        private void MissionHolder_OnMainMissionCompleted(MissionSO mission) => _mainMissionCompleted = true;

        private void Door_OnBlocked(Vector3 position)
        {
            if (lockedDoor != null && Vector3.Distance(position, lockedDoor.transform.position) < 2f)
            {
                _doorRattled = true;
                return;
            }

            // Porta de lição ainda fechada: alguém do chat explica (sem repetir a cada tentativa).
            if (_finished || !TutorialDoorGate.IsClosedGateAt(position) || Time.time < _nextGateComment) return;
            if (_player != null && Vector3.Distance(_player.transform.position, position) > 4f) return;

            _nextGateComment = Time.time + 8f;
            SayNow("GateClosed", "GateWaitChat");
        }

        /// <summary>
        /// No tutorial ninguém morre: depois de cada golpe o jogador volta a ficar inteiro. Na terceira
        /// vez que o monstro alcança, a fuga recomeça do início do corredor.
        /// </summary>
        private void Health_OnAnyHealthChanged(Health health, float previous, float current)
        {
            if (_finished || health == null || health != _health) return;
            if (current >= previous) return;

            _hitsTaken++;
            StartCoroutine(HealAfterHit());
        }

        private IEnumerator HealAfterHit()
        {
            yield return new WaitForSeconds(1.2f);

            if (_health != null) _health.RestoreHealth(_health.MaxHealth);

            if (!_inFuga)
            {
                SayNow("HitSafe", "HitCareful");
                yield break;
            }

            if (_hitsTaken < 3)
            {
                SayNow("HitRun", "HitHurts");
                yield break;
            }

            _hitsTaken = 0;

            SayNow("HitAgain", "HitCloseDoors");

            if (monsterRemote != null) monsterRemote.SendHome();

            yield return new WaitForSeconds(1.5f);

            if (TutorialNetworkBootstrap.Instance != null) TutorialNetworkBootstrap.Instance.Teleport(fugaRetryPoint);

            yield return new WaitForSeconds(2.5f);

            ReleaseMonster();
        }

        // ------------------------------------------------------------------ chat e objetivos

        // Daqui para baixo, título, objetivo e fala são chaves da tabela "Tutorial" (TutorialText).

        private void Step(int step, string title, string objective)
        {
            _step = step;
            _stepTitle = title;

            SetObjective(objective);
        }

        private void SetObjective(string objective, params object[] arguments)
        {
            _objective = objective;
            _objectiveArguments = arguments;

            if (hud != null) hud.SetObjective(_step, TotalSteps, TutorialText.Get(_stepTitle), TutorialText.Get(objective, arguments));
        }

        /// <summary>O que já está na tela, de novo no idioma novo. As mensagens já ditas no chat ficam.</summary>
        private void MenuText_OnLanguageChanged()
        {
            if (_objective != null) SetObjective(_objective, _objectiveArguments);
            if (_ready) RefreshMarkerLabels();
            if (_finished) ShowEndCard();
        }

        /// <summary>
        /// Começa um assunto novo com alguém sorteado da turma (nunca quem puxou o assunto anterior).
        /// Quem começa termina: todas as falas e dicas do assunto saem com o mesmo nome.
        /// </summary>
        private string NewTopic()
        {
            string who;

            do who = Teachers[UnityEngine.Random.Range(0, Teachers.Length)];
            while (who == _topic);

            _topic = who;
            return who;
        }

        private string Speaker => _topic ?? Dev;

        /// <summary>Fala do assunto atual na fila: sai no ritmo de leitura, ninguém espera por ela.</summary>
        private void Say(string key) => Enqueue(new Line(Speaker, key, null));

        /// <summary>Fala com nome fixo (apresentação e despedida), fora do assunto atual.</summary>
        private void SayAs(string who, string key) => Enqueue(new Line(who, key, null));

        /// <summary>
        /// Fala que ensina uma ação: se o jogador já fez (<paramref name="done"/>) quando chegar a vez
        /// dela, ela é descartada.
        /// </summary>
        private void Teach(Func<bool> done, string key, params object[] arguments) => Enqueue(new Line(Speaker, key, done, arguments));

        /// <summary>
        /// Aviso que não pode esperar a fila (golpe do monstro, porta de lição): entra na frente das
        /// falas pendentes, na ordem dada.
        /// </summary>
        private void SayNow(params string[] keys)
        {
            for (int i = 0; i < keys.Length; i++) _speech.Insert(i, new Line(Speaker, keys[i], null));

            // Urgente, mas não colado na mensagem anterior: dá pelo menos 2 s para ler.
            _nextLineTime = Mathf.Min(_nextLineTime, Mathf.Max(Time.time, _lastPostTime + 2f));
        }

        private void Enqueue(Line line)
        {
            string text = line.Text;

            // Uma frase por mensagem, sem quebrar: a fala tem que caber no chat na fonte cheia.
            if (VisibleLength(text) > ChatLineBudget - line.Who.Length - 2)
            {
                Debug.LogWarning($"Tutorial: fala longa para o chat ({VisibleLength(text)} letras com {line.Who}): {text}");
            }

            _speech.Add(line);
        }

        private void Speak()
        {
            if (Time.time < _nextLineTime) return;

            while (_speech.Count > 0)
            {
                Line line = _speech[0];
                _speech.RemoveAt(0);

                // Ensina algo que o jogador já fez: descartada.
                if (line.Skip != null && line.Skip()) continue;

                string text = line.Text;
                Post(line.Who, text);
                _lastPostTime = Time.time;

                // Quem está começando lê devagar: tempo mínimo por mensagem, mais por letra.
                _nextLineTime = Time.time + Mathf.Max(minLineSeconds, VisibleLength(text) * secondsPerCharacter);
                return;
            }
        }

        /// <summary>Espera a fila esvaziar e a última mensagem ficar o tempo de leitura na tela.</summary>
        private IEnumerator WaitSpeech()
        {
            while (_speech.Count > 0 || Time.time < _nextLineTime) yield return null;
        }

        private static void Post(string viewer, string text) => TutorialChat.Post(viewer, text);

        // O ChatUi encolhe a fonte quando o texto não cabe em duas linhas: com o nome junto, até uns
        // 45 caracteres a mensagem sai no tamanho cheio.
        private const int ChatLineBudget = 46;

        private static int VisibleLength(string text) => System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", string.Empty).Length;

        /// <summary>
        /// O cartão de doação aparece no topo, no centro, bem onde fica a faixa de objetivo: enquanto
        /// ele está na tela (chegou agora ou o jogador abriu com a tecla de doação), a faixa desce para
        /// baixo dele; sem cartão, ela volta para cima.
        /// </summary>
        private void FollowDonationCard()
        {
            if (hud == null) return;

            bool cardShown = _donationUi != null
                             && _donationUi.isActiveAndEnabled
                             && GetField(_donationUi, "_isCardShown") is true;

            float target = cardShown ? DonationCardHeight : 0f;
            if (Mathf.Approximately(_bannerDrop, target)) return;

            _bannerDrop = Mathf.MoveTowards(_bannerDrop, target, 1200f * Time.unscaledDeltaTime);
            hud.SetBannerDrop(_bannerDrop);
        }

        /// <summary>
        /// No tutorial o chat é só da turma que ensina: a conversa da plateia (falas soltas e reações
        /// automáticas do jogo) é descartada antes de sair. As falas do tutorial não passam pela
        /// ChatDirector, então não são afetadas.
        /// </summary>
        private void MuteAudienceChat()
        {
            if (_chatDirector == null) return;

            if (GetField(_chatDirector, "_queue") is System.Collections.IList queue && queue.Count > 0) queue.Clear();

            // Uma reação pode entrar e sair da fila dela no mesmo quadro, antes da limpeza acima:
            // com o intervalo dela sempre cheio, nada sai.
            SetField(_chatDirector, "_gapTimer", 30f);
        }

        /// <summary>
        /// Espera <paramref name="done"/> ficar verdadeiro, conferindo a todo quadro. Sem progresso
        /// por <paramref name="firstHint"/> segundos (contados depois que as falas pendentes saíram),
        /// quem puxou o assunto manda a primeira dica; depois uma a cada <paramref name="repeat"/>
        /// segundos. Cada dica sai uma vez só. A dica que chegar depois de a ação estar feita é
        /// descartada.
        /// </summary>
        private IEnumerator WaitFor(Func<bool> done, float firstHint, float repeat, params string[] hints)
        {
            float timer = 0f;
            int next = 0;

            while (!done())
            {
                if (_speech.Count == 0 && Time.time >= _nextLineTime) timer += Time.deltaTime;

                float threshold = next == 0 ? firstHint : repeat;

                if (hints != null && next < hints.Length && timer >= threshold)
                {
                    timer = 0f;
                    Teach(done, hints[next]);
                    next++;
                }

                yield return null;
            }
        }

        private IEnumerator WaitFor(Func<bool> done, float firstHint, params string[] hints) =>
            WaitFor(done, firstHint, Mathf.Max(8f, firstHint), hints);


        // ------------------------------------------------------------------ reflexão

        private static object GetField(object target, string name)
        {
            FieldInfo field = FindField(target.GetType(), name);
            return field?.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = FindField(target.GetType(), name);

            if (field == null)
            {
                Debug.LogWarning($"Tutorial: campo {name} não existe em {target.GetType().Name}.");
                return;
            }

            field.SetValue(target, value);
        }

        private static FieldInfo FindField(Type type, string name)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null) return field;
            }

            return null;
        }
    }
}
