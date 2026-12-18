using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace ZoomMod
{
    internal static class ZoomState
    {
        public const float BaseSize = 3f;   // tamanho padrão da câmera do jogo
        public const float Step = 0.1f;     // 10% por "clique" do scroll
        public const float MaxZoom = 3f;    // 300% máximo

        // true  = ao fechar a task, o zoom volta ao que você estava usando
        // false = ao fechar a task, o zoom continua em 100%
        public static bool VoltarZoomDepoisDaTask = true;

        public static float Wanted = 1f;    // zoom que o jogador escolheu com o scroll
        public static float Zoom = 1f;      // zoom realmente aplicado agora (1.0 = 100%)
        private static float _applied = 1f;

        private static Vector3? _shadowBase;
        private static TextMeshPro _label;
        private static Vector3 _labelBaseScale;

        private static readonly Dictionary<int, float> _camBase = new Dictionary<int, float>();
        private static bool _loggedCameras;
        private static readonly BepInEx.Logging.ManualLogSource Log =
            BepInEx.Logging.Logger.CreateLogSource("ZoomMod");

        // Estamos numa partida de verdade (não no lobby)?
        private static bool InMatch()
        {
            if (LobbyBehaviour.Instance != null) return false;   // lobby
            if (ShipStatus.Instance == null) return false;       // sem mapa carregado
            if (IntroCutscene.Instance != null) return false;    // cena de introdução
            return true;
        }

        // Regras de quando o zoom pode ser usado
        public static bool CanZoom()
        {
            if (!InMatch()) return false;                       // sem zoom no lobby
            var p = PlayerControl.LocalPlayer;
            if (p == null || p.Data == null) return false;
            if (p.Data.IsDead) return false;                    // morto: sem zoom
            if (p.inVent || p.walkingToVent) return false;      // sem zoom nos dutos
            if (MeetingHud.Instance != null) return false;      // sem zoom na reunião
            if (ExileController.Instance != null) return false; // sem zoom na ejeção
            return true;
        }

        public static void Tick()
        {
            var hud = HudManager.Instance;
            if (hud == null || Camera.main == null) return;

            bool can = CanZoom();
            bool inTask = Minigame.Instance != null;

            if (!can)
            {
                // lobby, duto, reunião, ejeção ou morto: zoom volta ao normal
                Wanted = 1f;
            }
            else if (!inTask)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (scroll != 0f)
                {
                    // scroll para baixo = aumenta o zoom (vê mais área); para cima = diminui
                    Wanted = Mathf.Clamp(Wanted - scroll * Step, 1f, MaxZoom);
                }
            }
            else if (!VoltarZoomDepoisDaTask)
            {
                Wanted = 1f;
            }

            // Com task aberta, o zoom fica em 100% (mas lembra o valor para depois)
            float effective = (can && !inTask) ? Wanted : 1f;
            Zoom = effective;

            if (!Mathf.Approximately(Zoom, _applied))
            {
                Apply(hud, Zoom);
                _applied = Zoom;
            }

            UpdateLabel(hud);
        }

        private static void Apply(HudManager hud, float z)
        {
            float size = BaseSize * z;

            // Câmera do mundo
            Camera.main.orthographicSize = size;

            // Câmera da UI: faz os botões e painéis (ex.: sabotagem) diminuírem junto
            if (hud.UICamera != null)
                hud.UICamera.orthographicSize = size;

            // Câmeras da sombra/luz: precisam acompanhar o zoom,
            // senão a visão aumenta e dá para ver através da parede
            ScaleShadowCameras(z);

            // Escala a sombra para cobrir a tela inteira
            if (hud.ShadowQuad != null)
            {
                var t = hud.ShadowQuad.transform;
                if (_shadowBase == null) _shadowBase = t.localScale;
                if (Mathf.Approximately(z, 1f))
                    t.localScale = _shadowBase.Value;
                else
                    t.localScale = _shadowBase.Value * z;
            }

            // Reposiciona os elementos da UI para a nova proporção
            ResolutionManager.ResolutionChanged.Invoke(
                (float)Screen.width / Screen.height,
                Screen.width, Screen.height, Screen.fullScreen);
        }

        private static void ScaleShadowCameras(float z)
        {
            var cams = Object.FindObjectsOfType<Camera>();

            // Escreve no log uma vez a lista de câmeras, para ajudar a achar erros
            if (!_loggedCameras)
            {
                _loggedCameras = true;
                for (int i = 0; i < cams.Length; i++)
                {
                    var c = cams[i];
                    if (c == null) continue;
                    Log.LogInfo($"Camera: '{c.name}' ortho={c.orthographic} size={c.orthographicSize} enabled={c.enabled}");
                }
            }

            for (int i = 0; i < cams.Length; i++)
            {
                var cam = cams[i];
                if (cam == null || cam == Camera.main) continue;
                if (!cam.orthographic) continue;

                string n = cam.name.ToLowerInvariant();
                if (!n.Contains("shadow") && !n.Contains("light")) continue;

                int id = cam.GetInstanceID();
                if (!_camBase.ContainsKey(id)) _camBase[id] = cam.orthographicSize;
                cam.orthographicSize = _camBase[id] * z;
            }
        }

        private static void UpdateLabel(HudManager hud)
        {
            if (_label == null)
            {
                // Clona o texto de um botão só para herdar a fonte do jogo
                var src = hud.KillButton != null ? hud.KillButton.buttonLabelText : null;
                if (src == null) return;

                _label = Object.Instantiate(src, hud.transform);
                _label.gameObject.name = "ZoomPercentLabel";
                _label.alignment = TextAlignmentOptions.Center;
                _label.enableWordWrapping = false;
                _label.fontSize = 3f;

                var translator = _label.GetComponent<TextTranslatorTMP>();
                if (translator != null) Object.Destroy(translator);

                _labelBaseScale = _label.transform.localScale;
            }

            bool show = Zoom > 1.001f;
            _label.gameObject.SetActive(show);
            if (!show) return;

            _label.text = $"Zoom: {Mathf.RoundToInt(Zoom * 100f)}%";

            // Fica no topo da tela e com tamanho visual constante
            float uiSize = hud.UICamera != null ? hud.UICamera.orthographicSize : BaseSize;
            float zPos = hud.KillButton != null ? hud.KillButton.transform.localPosition.z : -10f;
            _label.transform.localPosition = new Vector3(0f, uiSize - 0.4f * Zoom, zPos);
            _label.transform.localScale = _labelBaseScale * Zoom;
        }

        public static void ResetAll()
        {
            Wanted = 1f;
            Zoom = 1f;
        }
    }
}
