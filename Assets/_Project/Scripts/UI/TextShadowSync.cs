using TMPro;
using UnityEngine;

namespace PatiPatlatma.UI
{
    /// <summary>
    /// Piksel yazı tipinin Bitmap shader'ında gölge/kontur yoktur; gölge, bir piksel kaydırılmış koyu bir kopyadır.
    /// Bu bileşen kopyanın metnini ve görünürlüğünü asıl metinle eşit tutar (metin çalışma anında değişebilir).
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class TextShadowSync : MonoBehaviour
    {
        [SerializeField] private TMP_Text shadow;

        private TMP_Text _text;

        public void Configure(TMP_Text shadowText) => shadow = shadowText;

        private void Awake() => _text = GetComponent<TMP_Text>();

        private void LateUpdate()
        {
            if (shadow == null) return;
            if (!ReferenceEquals(shadow.text, _text.text)) shadow.text = _text.text;
        }
    }
}
