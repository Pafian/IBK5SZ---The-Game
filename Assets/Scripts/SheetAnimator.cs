using System.Collections;
using UnityEngine;

// Sprite-sheet alapú támadás- és halálanimációt játszik le Animator nélkül.
public sealed class SheetAnimator : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Sprite[] idleFrames;
    private Sprite[] attackFrames;
    private Sprite[] deathFrames;
    private Vector3 baseScale;
    private Coroutine currentAnimation;
    private bool isDead;

    public void Configure(string resourceFolder, string attackSheet, string deathSheet)
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        attackFrames = LoadFrames(resourceFolder + "/" + attackSheet);
        deathFrames = LoadFrames(resourceFolder + "/" + deathSheet);
    }

    public float PlayAttack()
    {
        if (isDead || attackFrames == null || attackFrames.Length == 0) return 0f;
        StartAnimation(PlayFrames(attackFrames, false));
        return attackFrames.Length * 0.07f;
    }

    public void PlayDeath()
    {
        if (isDead) return;
        isDead = true;
        if (deathFrames != null && deathFrames.Length > 0)
        {
            StartAnimation(PlayFrames(deathFrames, true));
        }
    }

    private Sprite[] LoadFrames(string resourcePath)
    {
        Sprite[] frames = Resources.LoadAll<Sprite>(resourcePath);
        return frames != null && frames.Length > 0 ? frames : null;
    }

    private void StartAnimation(IEnumerator animation)
    {
        if (currentAnimation != null) StopCoroutine(currentAnimation);
        currentAnimation = StartCoroutine(animation);
    }

    private IEnumerator PlayFrames(Sprite[] frames, bool death)
    {
        float frameTime = death ? 0.09f : 0.07f;
        for (int i = 0; i < frames.Length; i++)
        {
            if (spriteRenderer != null) spriteRenderer.sprite = frames[i];
            yield return new WaitForSeconds(frameTime);
        }

        if (death)
        {
            if (spriteRenderer != null) spriteRenderer.enabled = false;
        }
        else if (!isDead)
        {
            transform.localScale = baseScale;
        }

        currentAnimation = null;
    }
}
