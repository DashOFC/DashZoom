using TMPro;
using UnityEngine;

namespace ZoomMod
{
    internal static class ZoomState
    {
        public const float BaseSize = 3f;   // tamanho padrão da câmera do jogo
        public const float Step = 0.1f;     // 10% por "clique" do scroll
        public const float MaxZoom = 3f;    // 300% máximo

        public static float Zoom = 1f;      // 1.0 = 100%
        private static float _applied = 1f;

        private static Vector3? _shadowBase;
        private static TextMeshPro _label;
        private static Vector3 _labelBaseScale;

        // Regras de quando o zoom pode ser usado
        public static bool CanZoom()
        {
            var p = PlayerControl.LocalPlayer;
            if (p == null || p.Data == null) return false;
            if (p.Data.IsDead) return false;                    // fantasma: outro mod cuida
            if (p.inVent || p.walkingToVent) return false;      // sem zoom nos dutos
            if (MeetingHud.Instance != null) return false;      // sem zoom na reunião
            if (ExileController.Instance != null) return false; // sem zoom na ejeção
            return true;
        }

        public static void Tick()
        {
            var hud = HudManager.Instance;
            if (hud == null || Camera.main == null) return;

            // Se não pode usar zoom, volta ao normal automaticamente
            if (!CanZoom())
            {
                Zoom = 1f;
            }
            else
            {
                float scroll = Input.mouseScrollDelta.y;
                if (scroll != 0f)
                {
                    // scroll para baixo = aumenta o zoom (vê mais área); para cima = diminui
                    Zoom = Mathf.Clamp(Zoom - scroll * Step, 1f, MaxZoom);
                }
            }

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

            // Escala a sombra para as paredes continuarem bloqueando a visão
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
            Zoom = 1f;
        }
    }
}
