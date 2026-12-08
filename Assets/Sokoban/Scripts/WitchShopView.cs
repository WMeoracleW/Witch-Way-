using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static WitchUiPaint;

[DisallowMultipleComponent]
public sealed class WitchShopView : MonoBehaviour
{
    [SerializeField] private RectTransform runesPage, boostersPage, runeUnderline, boosterUnderline;
    [SerializeField] private TMP_Text wallet, reset, status, price, undoStock, hintStock, runesTabLabel, boostsTabLabel;
    [SerializeField] private Button buyRunes, watchRunes, buyUndo, buyHint, watchUndo, watchHint;

    private Action updateHud;
    private bool restoreTime, pending;
    private float previousTimeScale;
    internal bool Visible => gameObject.activeSelf;

    internal void Initialize(Action refreshHud)
    {
        updateHud = refreshHud;
        gameObject.SetActive(false);
        Select(false);
    }

    public void ShowRunes() => Select(false);
    public void ShowBoosters() => Select(true);
    public void BuyUndo() => Buy(BoosterType.Undo);
    public void BuyHint() => Buy(BoosterType.Hint);
    public void WatchForRunes() => Watch(WitchAdReward.Runes);
    public void WatchForUndo() => Watch(WitchAdReward.Undo);
    public void WatchForHint() => Watch(WitchAdReward.Hint);

    internal void Open(bool gameplay)
    {
        restoreTime = gameplay;
        previousTimeScale = Time.timeScale;
        if (restoreTime)
            Time.timeScale = 0f;
        transform.SetAsLastSibling();
        gameObject.SetActive(true);
        Select(false);
        status.text = "";
        Refresh();
    }

    public void Close()
    {
        gameObject.SetActive(false);
        if (restoreTime)
            Time.timeScale = previousTimeScale;
        restoreTime = false;
        updateHud();
    }

    private void Select(bool boosters)
    {
        runesPage.gameObject.SetActive(!boosters);
        boostersPage.gameObject.SetActive(boosters);
        runesTabLabel.color = boosters ? Lavender : LightGold;
        boostsTabLabel.color = boosters ? LightGold : Lavender;
        runeUnderline.gameObject.SetActive(!boosters);
        boosterUnderline.gameObject.SetActive(boosters);
    }

    private void Buy(BoosterType type)
    {
        if (BoosterInventory.TryBuy(type))
            status.text = type == BoosterType.Undo ? "+1 Undo Spell added." : "+1 Witch's Hint added.";
        Refresh();
        updateHud();
    }

    private async void Watch(WitchAdReward reward)
    {
        IWitchCommerce provider = WitchCommerce.Provider;
        if (pending || provider == null || !provider.RewardedAdAvailable || BoosterInventory.AdsRemaining <= 0)
            return;

        pending = true;
        Refresh();
        string message;
        try
        {
            bool completed = await provider.ShowRewardedAd();
            message = completed && BoosterInventory.GrantAd(reward) ? "Reward added." : "Video reward unavailable.";
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            message = "Video unavailable. Try again later.";
        }
        FinishRequest(message);
    }

    public async void PurchaseRunes()
    {
        IWitchCommerce provider = WitchCommerce.Provider;
        if (pending || string.IsNullOrEmpty(provider?.RunePackPrice))
            return;

        pending = true;
        Refresh();
        string message = "Purchase closed.";
        try
        {
            if (await provider.BuyRunePack()) message = "100 Runes added.";
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            message = "Purchase unavailable. Try again later.";
        }
        FinishRequest(message);
    }

    private void FinishRequest(string message)
    {
        pending = false;
        if (status == null) return;
        status.text = message;
        updateHud();
        Refresh();
    }

    internal void Refresh()
    {
        if (!Visible) return;
        BoosterInventory.RefreshDailyAllowance();
        IWitchCommerce provider = WitchCommerce.Provider;
        wallet.text = $"Runes: {BoosterInventory.Runes}";
        undoStock.text = Stock(BoosterType.Undo);
        hintStock.text = Stock(BoosterType.Hint);
        price.text = provider?.RunePackPrice ?? "Store unavailable";
        int ads = BoosterInventory.AdsRemaining;
        bool adReady = provider != null && provider.RewardedAdAvailable;
        reset.text = BoosterInventory.RefillText() + (adReady ? $"   •   Ad rewards: {ads}/{BoosterInventory.AdLimit}" : "   •   Videos unavailable");
#if UNITY_EDITOR
        reset.text = "Editor test shop   •   " + reset.text;
#endif
        watchRunes.interactable = watchUndo.interactable = watchHint.interactable = !pending && adReady && ads > 0;
        buyRunes.interactable = !pending && !string.IsNullOrEmpty(provider?.RunePackPrice);
        buyUndo.interactable = BoosterInventory.Runes >= BoosterInventory.UndoPrice;
        buyHint.interactable = BoosterInventory.Runes >= BoosterInventory.HintPrice;
    }

    private static string Stock(BoosterType type) =>
        $"Free {BoosterInventory.FreeUses(type)}/3   •   Extra {BoosterInventory.PurchasedUses(type)}";
}
