using UnityEngine;

public class AnimationUI : MonoBehaviour
{
    [SerializeField] private RectTransform logo;
    [SerializeField] private CanvasGroup inicioGrupo;

    [SerializeField] private float retrasoInicio = 1.5f;
    [SerializeField] private float duracionMovimiento = 1.2f;
    [SerializeField] private float posicionFinalX = 0f;

    [SerializeField] private float tiempoVisible = 2f;
    [SerializeField] private float duracionDesvanecimiento = 2f;

    private void Start()
    {
        inicioGrupo.alpha = 1f;
        inicioGrupo.blocksRaycasts = true;

        LeanTween.delayedCall(gameObject, retrasoInicio, AnimarLogo);
    }

    private void AnimarLogo()
    {
        LeanTween.moveX(logo, posicionFinalX, duracionMovimiento)
            .setEase(LeanTweenType.easeOutCubic)
            .setOnComplete(DesvanecerInicio);
    }

    private void DesvanecerInicio()
    {
        LeanTween.alphaCanvas(inicioGrupo, 0f, duracionDesvanecimiento)
            .setDelay(tiempoVisible)
            .setEase(LeanTweenType.easeInOutSine)
            .setOnComplete(() => inicioGrupo.blocksRaycasts = false);
    }
}