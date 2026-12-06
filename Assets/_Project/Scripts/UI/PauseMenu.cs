using GasSafari.Level;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GasSafari.UI
{
    // Menú de pausa (docs/07 §4). Se abre y cierra con PauseController y se maneja con mando o teclado.
    public class PauseMenu : MonoBehaviour
    {
        [SerializeField] private PauseController controller;
        [SerializeField] private UIStrings strings;
        [SerializeField] private GameObject panel;
        [SerializeField] private Button resume;
        [SerializeField] private Button restartCheckpoint;
        [SerializeField] private Button restartLevel;
        [SerializeField] private Button options;
        [SerializeField] private Button controls;
        [SerializeField] private Button quit;
        [SerializeField] private GameObject votePanel;
        [SerializeField] private TMP_Text voteText;
        [SerializeField] private Button voteYes;
        [SerializeField] private Button voteNo;

        private Button photoButton;
        private Button helpButton;
        private Button[] actions;
        private PhotoMode photoMode;
        private RectTransform box;
        private Vector2 originalBoxSize;
        private Vector2 firstPosition;
        private Vector2 buttonStep;

        public bool IsVisible => panel.activeSelf;

        private void Awake()
        {
            panel.SetActive(false);
            votePanel.SetActive(false);
            BuildExtraButtons();
            BindLabels();
            resume.onClick.AddListener(controller.Close);
            restartCheckpoint.onClick.AddListener(() => controller.RequestCheckpointRestart(controller.Owner));
            restartLevel.onClick.AddListener(controller.RestartLevel);
            options.onClick.AddListener(controller.OpenOptions);
            controls.onClick.AddListener(controller.OpenControls);
            quit.onClick.AddListener(controller.QuitToMap);
            voteYes.onClick.AddListener(() => controller.CastVote(controller.NextVoter(), true));
            voteNo.onClick.AddListener(() => controller.CastVote(controller.NextVoter(), false));
        }

        private void BuildExtraButtons()
        {
            box = (RectTransform)quit.transform.parent;
            originalBoxSize = box.sizeDelta;
            firstPosition = ((RectTransform)resume.transform).anchoredPosition;
            buttonStep = ((RectTransform)restartCheckpoint.transform).anchoredPosition - firstPosition;
            helpButton = CloneButton("Button_help", OptionsOverlay.OpenHelp);
            photoButton = CloneButton("Button_pause.photo", OpenPhoto);
            actions = new[] { resume, restartCheckpoint, restartLevel, options, controls, helpButton, photoButton, quit };
            photoMode = gameObject.AddComponent<PhotoMode>();
        }

        private Button CloneButton(string name, UnityEngine.Events.UnityAction action)
        {
            var button = Instantiate(quit, box);
            button.name = name;
            button.transform.SetSiblingIndex(quit.transform.GetSiblingIndex());
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
            return button;
        }

        private void OpenPhoto()
        {
            if (controller.IsOpen && controller.StopsTime && photoMode.Begin(Camera.main, controller.Owner))
                panel.SetActive(false);
        }

        private void ShowAfterPhoto()
        {
            panel.SetActive(true);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(photoButton.gameObject);
        }

        // Los rótulos de la escena construida se leen por clave: cambian con el idioma y el tamaño de texto.
        private void BindLabels()
        {
            var title = panel.transform.Find("Box/Title");
            if (title != null)
                LocalizedText.Bind(title.GetComponent<TMP_Text>(), "pause.title");
            BindButton(resume, "pause.resume");
            BindButton(restartCheckpoint, "pause.restart_checkpoint");
            BindButton(restartLevel, "pause.restart_level");
            BindButton(options, "pause.options");
            BindButton(controls, "pause.controls");
            BindButton(helpButton, "help.title");
            BindButton(photoButton, "pause.photo");
            BindButton(quit, "pause.quit");
            BindButton(voteYes, "pause.yes");
            BindButton(voteNo, "pause.no");
        }

        private static void BindButton(Button button, string key) =>
            LocalizedText.Bind(button.GetComponentInChildren<TMP_Text>(true), key);

        private void OnEnable()
        {
            controller.Opened += OnOpened;
            controller.Closed += OnClosed;
            controller.VoteChanged += RefreshVote;
            photoMode.ReturnedToPause += ShowAfterPhoto;
        }

        private void OnDisable()
        {
            controller.Opened -= OnOpened;
            controller.Closed -= OnClosed;
            controller.VoteChanged -= RefreshVote;
            photoMode.ReturnedToPause -= ShowAfterPhoto;
        }

        // Primer botón seleccionado al abrir.
        private void OnOpened(Core.PlayerSlot owner)
        {
            bool online = Core.Services.Session.IsOnline;
            restartCheckpoint.gameObject.SetActive(!online);
            restartLevel.gameObject.SetActive(!online);
            photoButton.gameObject.SetActive(!online);
            int visibleCount = 0;
            foreach (var button in actions)
            {
                if (button.gameObject.activeSelf)
                    ((RectTransform)button.transform).anchoredPosition = firstPosition + buttonStep * visibleCount++;
            }
            box.sizeDelta = originalBoxSize + Vector2.up * (-buttonStep.y * (visibleCount - 6));
            BindButton(quit, online ? "online.leave" : "pause.quit");
            panel.SetActive(true);
            UiFactory.LinkVertical(actions);
            votePanel.SetActive(false);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(resume.gameObject);
        }

        private void OnClosed()
        {
            photoMode.End();
            panel.SetActive(false);
        }

        private void RefreshVote()
        {
            var vote = controller.Vote;
            bool pending = vote.Result == VoteResult.Pending;
            votePanel.SetActive(pending);
            if (!pending)
                return;
            voteText.SetText(strings.Get("pause.vote"), vote.Yes, vote.No, vote.Voters / 2 + 1);
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(voteYes.gameObject);
        }
    }
}
