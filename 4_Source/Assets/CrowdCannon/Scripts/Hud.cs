using UnityEngine;
using UnityEngine.UI;

namespace CrowdCannon
{
    /// <summary>
    /// Screen UI: the animated "hold and drag" hint, the level label, the coin counter, the reward
    /// popup over the tower and the result panel (Level Complete or Try Again) with its button.
    /// </summary>
    public class Hud : MonoBehaviour
    {
        [Header("Hint")]
        public RectTransform hintRoot;
        public RectTransform hintFinger;
        public RectTransform hintArrowLeft;
        public RectTransform hintArrowRight;
        [Tooltip("How far the tutorial hand slides left and right (screen units).")]
        public float fingerTravel = 170f;

        [Tooltip("The hint banner's text (Hold to Shoot, or Tap to Fight on the boss round).")]
        public Text hintText;
        [Header("Champion")]
        public Text championHint;
        [Header("Boss")]
        [Tooltip("BOSS FIGHT! banner that slams in when the boss roars.")]
        public RectTransform bossBanner;
        public CanvasGroup bossBannerGroup;
        [Header("Callouts")]
        [Tooltip("Floating texts over the world (x5!, UPGRADE!).")]
        public Text[] pops;

        [Header("Base")]
        [Tooltip("One pip per enemy the base can take; a pip greys out each time an enemy gets through.")]
        public Image[] basePips;
        [Tooltip("Colour of a base life (the red pips at the top right).")]
        public Color basePipColor = new Color(1f, 0.35f, 0.35f);
        [Tooltip("Colour of a lost base life.")]
        public Color basePipLostColor = new Color(0.3f, 0.3f, 0.35f, 0.8f);
        [Tooltip("Full-screen red edge that flashes when an enemy reaches the base.")]
        public Image dangerFlash;

        [Header("End card (playable ad)")]
        public CanvasGroup endCard;
        public RectTransform endCardContent;
        public Text endCardTitle;
        public Text endCardTagline;
        public Button installButton;
        public Button endCardBackground;
        [Tooltip("A tap anywhere on the end card opens the store. Off: only the INSTALL button does.")]
        public bool tapAnywhereInstalls = true;

        [Header("Brand (after the first touch)")]
        [Tooltip("Game logo and Download button, shown once the player first touches the screen.")]
        public RectTransform brandRoot;
        [Tooltip("Size of the logo and DOWNLOAD button at the top left.")]
        public float brandSize = 1f;
        public Button downloadButton;

        [Header("Top bar")]
        public Text levelText;
        public Text coinsText;
        public RectTransform coinsIcon;

        [Header("Popups and result panel")]
        public Text rewardPopup;
        public CanvasGroup resultPanel;
        public RectTransform resultContent;
        public Text resultTitle;
        public GameObject rewardRow;
        public Text rewardText;
        public Button resultButton;
        public Text resultButtonLabel;
        public Image resultButtonImage;
        [Tooltip("Result panel button colour after a win.")]
        public Color winButtonColor = new Color(0.28f, 0.8f, 0.36f);
        [Tooltip("Result panel button colour after a loss.")]
        public Color loseButtonColor = new Color(1f, 0.55f, 0.15f);
        [Tooltip("Result panel title colour after a win.")]
        public Color winTitleColor = new Color(1f, 0.85f, 0.2f);
        [Tooltip("Result panel title colour after a loss.")]
        public Color loseTitleColor = new Color(1f, 0.45f, 0.4f);

        public bool HintVisible { get { return hintRoot != null && hintRoot.gameObject.activeSelf; } }
        public bool ResultShown { get; private set; }
        public bool ShowingWin { get; private set; }
        public bool EndCardShown { get; private set; }
        public bool BrandShown { get { return brandRoot != null && brandRoot.gameObject.activeSelf; } }
        float brandT = -1f;

        CrowdGame game;
        float t;
        float resultT = -1f;
        float popupT = -1f;
        Vector3 popupWorld;
        int shownCoins;
        float coinBump;
        float dangerT = -1f;
        float endT = -1f;
        float[] pipBump = new float[0];
        float bossT = -1f;
        float[] popT;
        Vector3[] popWorld;
        Vector3[] popScale;
        int nextPop;

        public void Init(CrowdGame owner)
        {
            game = owner;
            if (resultButton != null)
            {
                resultButton.onClick.RemoveAllListeners();
                resultButton.onClick.AddListener(OnResultButton);
            }
            if (installButton != null)
            {
                installButton.onClick.RemoveAllListeners();
                installButton.onClick.AddListener(OnInstall);
            }
            if (endCardBackground != null)
            {
                endCardBackground.onClick.RemoveAllListeners();
                endCardBackground.onClick.AddListener(OnInstall);
            }
            if (downloadButton != null)
            {
                downloadButton.onClick.RemoveAllListeners();
                downloadButton.onClick.AddListener(OnInstall);
            }
            if (brandRoot != null) brandRoot.gameObject.SetActive(false);
            brandT = -1f;
        }

        /// <summary>Pops in the logo and Download button (once).</summary>
        public void ShowBrand()
        {
            if (brandRoot == null || brandRoot.gameObject.activeSelf) return;
            brandRoot.gameObject.SetActive(true);
            brandT = 0f;
        }

        public void ResetHud()
        {
            ResultShown = false;
            ShowingWin = false;
            resultT = -1f;
            popupT = -1f;
            if (hintRoot != null) hintRoot.gameObject.SetActive(true);
            SetChampionHint(false);
            if (rewardPopup != null) rewardPopup.gameObject.SetActive(false);
            if (resultPanel != null)
            {
                resultPanel.alpha = 0f;
                resultPanel.blocksRaycasts = false;
                resultPanel.interactable = false;
                resultPanel.gameObject.SetActive(false);
            }
            EndCardShown = false;
            endT = -1f;
            if (endCard != null)
            {
                endCard.alpha = 0f;
                endCard.blocksRaycasts = false;
                endCard.interactable = false;
                endCard.gameObject.SetActive(false);
            }
            dangerT = -1f;
            if (dangerFlash != null) dangerFlash.gameObject.SetActive(false);
            bossT = -1f;
            if (bossBanner != null) bossBanner.gameObject.SetActive(false);
            if (pops != null)
            {
                if (popT == null || popT.Length != pops.Length) { popT = new float[pops.Length]; popWorld = new Vector3[pops.Length]; popScale = new Vector3[pops.Length]; }
                for (int i = 0; i < pops.Length; i++) { popT[i] = -1f; if (pops[i] != null) pops[i].gameObject.SetActive(false); }
            }
            if (game != null) shownCoins = game.Coins;
            UpdateCoins();
        }

        /// <summary>Shows <paramref name="left"/> of <paramref name="max"/> base pips lit.</summary>
        public void SetBase(int left, int max)
        {
            if (basePips == null) return;
            if (pipBump.Length != basePips.Length) pipBump = new float[basePips.Length];
            for (int i = 0; i < basePips.Length; i++)
            {
                if (basePips[i] == null) continue;
                basePips[i].gameObject.SetActive(i < max);
                bool lit = i < left;
                if (!lit && basePips[i].color != basePipLostColor && Application.isPlaying) pipBump[i] = 1f;
                basePips[i].color = lit ? basePipColor : basePipLostColor;
            }
        }

        public void FlashDanger()
        {
            if (dangerFlash == null) return;
            dangerFlash.gameObject.SetActive(true);
            dangerT = 0f;
        }

        /// <summary>The playable ad's last screen: title, line and a pulsing Install button. A tap anywhere installs.</summary>
        public void ShowEndCard(bool won)
        {
            ShowEndCard(won, null);
        }

        /// <summary>Shows the end card with its own tagline (null: the win or loss line).</summary>
        public void ShowEndCard(bool won, string tagline)
        {
            EndCardShown = true;
            endT = 0f;
            if (hintRoot != null) hintRoot.gameObject.SetActive(false);
            SetChampionHint(false);
            if (endCardTagline != null) endCardTagline.text = tagline ?? (won ? "YOU TOOK EVERY TOWER!\nREADY FOR MORE?" : "SO CLOSE!\nPLAY THE FULL GAME");
            if (endCard != null)
            {
                endCard.gameObject.SetActive(true);
                endCard.alpha = 0f;
                endCard.blocksRaycasts = true;
                endCard.interactable = true;
            }
            // The same popup for every CTA: INSTALL, or a tap anywhere on it, opens the store.
            if (endCardBackground != null) endCardBackground.enabled = tapAnywhereInstalls;
            // Nothing else stays over it.
            if (resultPanel != null)
            {
                resultPanel.alpha = 0f;
                resultPanel.blocksRaycasts = false;
                resultPanel.interactable = false;
                resultPanel.gameObject.SetActive(false);
            }
            ResultShown = false;
            if (bossBanner != null) bossBanner.gameObject.SetActive(false);
        }

        public void SetHintText(string text)
        {
            if (hintText != null) hintText.text = text;
        }

        public void ShowBossBanner()
        {
            if (bossBanner == null) return;
            bossBanner.gameObject.SetActive(true);
            bossT = 0f;
            TickBossBanner(0f);
        }

        public bool BossBannerShown { get { return bossBanner != null && bossBanner.gameObject.activeSelf; } }

        /// <summary>A short text that pops up over a point in the world, rises and fades.</summary>
        public void Pop(Vector3 world, string text, Color color, float size = 1f)
        {
            if (pops == null || pops.Length == 0) return;
            if (popT == null || popT.Length != pops.Length) { popT = new float[pops.Length]; popWorld = new Vector3[pops.Length]; popScale = new Vector3[pops.Length]; for (int k = 0; k < pops.Length; k++) popT[k] = -1f; }
            int i = nextPop;
            nextPop = (nextPop + 1) % pops.Length;
            Text t = pops[i];
            if (t == null) return;
            t.text = text;
            t.color = color;
            t.gameObject.SetActive(true);
            popT[i] = 0f;
            popWorld[i] = world;
            popScale[i] = Vector3.one * size;
            PlaceAt(t.rectTransform, world);
        }

        public void HideHint()
        {
            if (hintRoot != null) hintRoot.gameObject.SetActive(false);
        }

        public void ShowRewardPopup(int reward, Vector3 world)
        {
            if (rewardPopup == null) return;
            rewardPopup.text = "+" + reward;
            rewardPopup.gameObject.SetActive(true);
            popupWorld = world;
            popupT = 0f;
            PlacePopup();
        }

        public void SetLevelTitle(string title)
        {
            if (levelText != null) levelText.text = title;
        }

        public void SetChampionHint(bool show)
        {
            if (championHint != null && championHint.gameObject.activeSelf != show) championHint.gameObject.SetActive(show);
        }

        public void ShowResult(bool won, int reward)
        {
            ShowResult(won, reward, won ? "PLAY AGAIN" : "RETRY");
        }

        public void ShowResult(bool won, int reward, string buttonText)
        {
            ResultShown = true;
            ShowingWin = won;
            if (resultTitle != null)
            {
                resultTitle.text = won ? "LEVEL COMPLETE!" : "TRY AGAIN!";
                resultTitle.color = won ? winTitleColor : loseTitleColor;
            }
            if (rewardRow != null) rewardRow.SetActive(won);
            if (rewardText != null) rewardText.text = "+" + reward;
            if (resultButtonLabel != null) resultButtonLabel.text = buttonText;
            if (resultButtonImage != null) resultButtonImage.color = won ? winButtonColor : loseButtonColor;
            if (resultPanel != null)
            {
                resultPanel.gameObject.SetActive(true);
                resultPanel.alpha = 0f;
                resultPanel.blocksRaycasts = true;
                resultPanel.interactable = true;
            }
            resultT = 0f;
        }

        public void Tick(float dt)
        {
            t += dt;
            if (hintRoot != null && hintRoot.gameObject.activeSelf)
            {
                float s = Mathf.Sin(t * 2.6f);
                if (hintFinger != null)
                {
                    hintFinger.anchoredPosition = new Vector2(s * fingerTravel, hintFinger.anchoredPosition.y);
                    float press = 1f - Mathf.Abs(Mathf.Cos(t * 2.6f)) * 0.15f;
                    hintFinger.localScale = new Vector3(press, press, 1f);
                }
                float a = 0.45f + 0.55f * Mathf.Abs(s);
                if (hintArrowLeft != null) hintArrowLeft.localScale = Vector3.one * (s < 0f ? 1f + 0.25f * -s : 0.9f) * a;
                if (hintArrowRight != null) hintArrowRight.localScale = Vector3.one * (s > 0f ? 1f + 0.25f * s : 0.9f) * a;
            }

            if (brandRoot != null && brandRoot.gameObject.activeSelf)
            {
                if (brandT >= 0f)
                {
                    brandT += dt;
                    float k = Mathf.Clamp01(brandT / 0.35f);
                    float pop = Mathf.Lerp(0.4f, 1f, 1f - (1f - k) * (1f - k)) + Mathf.Sin(k * Mathf.PI) * 0.08f;
                    brandRoot.localScale = new Vector3(pop * brandSize, pop * brandSize, 1f);
                    if (k >= 1f) brandT = -1f;
                }
                if (downloadButton != null)
                {
                    float s = 1f + Mathf.Sin(t * 5f) * 0.05f;
                    downloadButton.transform.localScale = new Vector3(s, s, 1f);
                }
            }
            if (championHint != null && championHint.gameObject.activeSelf)
            {
                float s = 1f + Mathf.Abs(Mathf.Sin(t * 6f)) * 0.08f;
                championHint.rectTransform.localScale = new Vector3(s, s, 1f);
            }

            if (popupT >= 0f)
            {
                popupT += dt;
                popupWorld += Vector3.up * dt * 2f;
                PlacePopup();
                float k = popupT / 1.4f;
                if (k >= 1f)
                {
                    popupT = -1f;
                    rewardPopup.gameObject.SetActive(false);
                }
                else
                {
                    float pop = k < 0.15f ? Mathf.Lerp(0.3f, 1.2f, k / 0.15f) : Mathf.Lerp(1.2f, 1f, Mathf.Min(1f, (k - 0.15f) / 0.15f));
                    rewardPopup.rectTransform.localScale = new Vector3(pop, pop, 1f);
                    Color c = rewardPopup.color;
                    c.a = k > 0.75f ? (1f - k) / 0.25f : 1f;
                    rewardPopup.color = c;
                }
            }

            // Count the coin total up to the real value.
            if (game != null && shownCoins != game.Coins && (popupT < 0f || popupT > 0.6f))
            {
                int step = Mathf.Max(1, Mathf.CeilToInt(Mathf.Abs(game.Coins - shownCoins) * dt * 4f));
                shownCoins = shownCoins < game.Coins ? Mathf.Min(game.Coins, shownCoins + step) : game.Coins;
                coinBump = 1f;
                UpdateCoins();
            }
            if (coinsIcon != null)
            {
                coinBump = Mathf.Max(0f, coinBump - dt * 4f);
                float s = 1f + coinBump * 0.2f;
                coinsIcon.localScale = new Vector3(s, s, 1f);
            }

            if (dangerT >= 0f && dangerFlash != null)
            {
                dangerT += dt;
                float k = dangerT / 0.6f;
                if (k >= 1f)
                {
                    dangerT = -1f;
                    dangerFlash.gameObject.SetActive(false);
                }
                else
                {
                    Color c = dangerFlash.color;
                    c.a = Mathf.Sin(k * Mathf.PI) * 0.8f;
                    dangerFlash.color = c;
                }
            }
            for (int i = 0; i < pipBump.Length && basePips != null && i < basePips.Length; i++)
            {
                if (pipBump[i] <= 0f || basePips[i] == null) continue;
                pipBump[i] = Mathf.Max(0f, pipBump[i] - dt * 3f);
                float s = 1f + Mathf.Sin(pipBump[i] * Mathf.PI) * 0.6f;
                basePips[i].rectTransform.localScale = new Vector3(s, s, 1f);
            }

            if (endT >= 0f && endCard != null)
            {
                endT += dt;
                endCard.alpha = Mathf.Clamp01(endT / 0.35f);
                if (endCardContent != null)
                {
                    float k = Mathf.Clamp01(endT / 0.45f);
                    float pop = Mathf.Lerp(0.6f, 1f, 1f - (1f - k) * (1f - k)) + Mathf.Sin(k * Mathf.PI) * 0.06f;
                    endCardContent.localScale = new Vector3(pop, pop, 1f);
                }
                if (installButton != null)
                {
                    float s = 1f + Mathf.Sin(endT * 6f) * 0.07f;
                    installButton.transform.localScale = new Vector3(s, s, 1f);
                }
            }

            if (bossT >= 0f) TickBossBanner(dt);
            if (pops != null && popT != null)
            {
                for (int i = 0; i < pops.Length && i < popT.Length; i++)
                {
                    if (popT[i] < 0f || pops[i] == null) continue;
                    popT[i] += dt;
                    float k = popT[i] / 0.95f;
                    if (k >= 1f) { popT[i] = -1f; pops[i].gameObject.SetActive(false); continue; }
                    popWorld[i] += Vector3.up * dt * 2.2f;
                    PlaceAt(pops[i].rectTransform, popWorld[i]);
                    float pop = k < 0.12f ? Mathf.Lerp(0.3f, 1.25f, k / 0.12f) : Mathf.Lerp(1.25f, 1f, Mathf.Min(1f, (k - 0.12f) / 0.15f));
                    pops[i].rectTransform.localScale = popScale[i] * pop;
                    Color c = pops[i].color;
                    c.a = k > 0.7f ? (1f - k) / 0.3f : 1f;
                    pops[i].color = c;
                }
            }

            if (resultT >= 0f && resultPanel != null)
            {
                resultT += dt;
                resultPanel.alpha = Mathf.Clamp01(resultT / 0.3f);
                if (resultContent != null)
                {
                    float k = Mathf.Clamp01(resultT / 0.35f);
                    float pop = k < 1f ? Mathf.Lerp(0.6f, 1f, 1f - (1f - k) * (1f - k)) + Mathf.Sin(k * Mathf.PI) * 0.08f : 1f;
                    resultContent.localScale = new Vector3(pop, pop, 1f);
                }
                if (resultButton != null)
                {
                    float s = 1f + Mathf.Sin(resultT * 6f) * 0.05f;
                    resultButton.transform.localScale = new Vector3(s, s, 1f);
                }
            }
        }

        void TickBossBanner(float dt)
        {
            bossT += dt;
            if (bossBanner == null) return;
            const float slam = 0.22f, hold = 1.6f, fade = 0.35f;
            float s, a;
            if (bossT < slam) { float k = bossT / slam; s = Mathf.Lerp(2.6f, 1f, k * k); a = k; }
            else if (bossT < slam + hold) { float k = (bossT - slam) / hold; s = 1f + Mathf.Sin(k * Mathf.PI * 6f) * 0.03f * (1f - k) + Mathf.Max(0f, 0.12f - (bossT - slam) * 0.8f); a = 1f; }
            else if (bossT < slam + hold + fade) { float k = (bossT - slam - hold) / fade; s = 1f + k * 0.25f; a = 1f - k; }
            else { bossT = -1f; bossBanner.gameObject.SetActive(false); return; }
            bossBanner.localScale = new Vector3(s, s, 1f);
            if (bossBannerGroup != null) bossBannerGroup.alpha = a;
        }

        void PlaceAt(RectTransform rt, Vector3 world)
        {
            if (rt == null || game == null || game.cam == null) return;
            Vector3 sp = game.cam.WorldToScreenPoint(world);
            Canvas cv = rt.GetComponentInParent<Canvas>();
            RectTransform canvasRect = cv != null ? cv.transform as RectTransform : null;
            if (canvasRect == null) return;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out local)) rt.anchoredPosition = local;
        }

        void PlacePopup()
        {
            if (rewardPopup == null || game == null || game.cam == null) return;
            Vector3 sp = game.cam.WorldToScreenPoint(popupWorld);
            RectTransform canvasRect = rewardPopup.canvas != null ? rewardPopup.canvas.transform as RectTransform : null;
            if (canvasRect == null) return;
            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, sp, null, out local))
            {
                rewardPopup.rectTransform.anchoredPosition = local;
            }
        }

        void UpdateCoins()
        {
            if (coinsText != null) coinsText.text = shownCoins.ToString();
        }

        void OnInstall()
        {
            if (game != null) game.OnInstallPressed();
            else StoreLink.Install();
        }

        void OnResultButton()
        {
            if (game == null) return;
            if (game.fx != null) game.fx.Play(Sound.Click);
            game.OnResultButton();
        }
    }
}
