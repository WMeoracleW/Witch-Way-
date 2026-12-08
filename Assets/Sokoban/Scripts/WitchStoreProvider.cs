using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Core;
using UnityEngine;
using UnityEngine.Advertisements;
using UnityEngine.Purchasing;

internal sealed class WitchStoreProvider : MonoBehaviour, IWitchCommerce, IUnityAdsInitializationListener,
    IUnityAdsLoadListener, IUnityAdsShowListener
{
    [Serializable]
    private sealed class Settings
    {
        public string androidGameId, androidRewardedUnit, iosGameId, iosRewardedUnit;
        public bool adTestMode = true;
    }

    private StoreController store;
    private TaskCompletionSource<bool> purchase, video;
    private string localizedPrice, gameId, rewardedId;
    private bool adLoaded, adLoading, testAds;
    private float retryAdAt = float.PositiveInfinity;
    private const string ProductId = WitchCommerce.RunePackProduct;
    public string RunePackPrice => localizedPrice;
    public bool RewardedAdAvailable => adLoaded && video == null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
#if UNITY_EDITOR
        WitchCommerce.Provider = new EditorShop();
#else
        WitchCommerce.Provider = null;
        if (Application.platform != RuntimePlatform.Android && Application.platform != RuntimePlatform.IPhonePlayer)
            return;
        var host = new GameObject("Witch Way Commerce");
        DontDestroyOnLoad(host);
        WitchCommerce.Provider = host.AddComponent<WitchStoreProvider>();
#endif
    }

    private async void Start()
    {
        TextAsset json = Resources.Load<TextAsset>("WitchStoreSettings");
        if (json != null)
        {
            Settings settings = JsonUtility.FromJson<Settings>(json.text);
            bool android = Application.platform == RuntimePlatform.Android;
            gameId = android ? settings.androidGameId : settings.iosGameId;
            rewardedId = android ? settings.androidRewardedUnit : settings.iosRewardedUnit;
            testAds = settings.adTestMode;
            if (!string.IsNullOrWhiteSpace(gameId) && !string.IsNullOrWhiteSpace(rewardedId))
                InitializeAds();
        }
        try
        {
            await UnityServices.InitializeAsync();
            if (this == null) return;
            store = UnityIAPServices.StoreController();
            store.OnStoreConnected += FetchCatalog;
            store.OnStoreDisconnected += _ => { localizedPrice = null; EndPurchase(false); };
            store.OnProductsFetched += products =>
            {
                localizedPrice = products.FirstOrDefault(p => p.definition.id == ProductId && p.availableToPurchase)?.metadata.localizedPriceString;
                store.FetchPurchases();
            };
            store.OnProductsFetchFailed += _ => localizedPrice = null;
            store.ProcessPendingOrdersOnPurchasesFetched(true);
            store.OnPurchasesFetched += _ => { };
            store.OnPurchasesFetchFailed += _ => Debug.LogWarning("Could not restore pending rune purchases.");
            store.OnPurchasePending += Deliver;
            store.OnPurchaseConfirmed += _ => { };
            store.OnPurchaseFailed += _ => EndPurchase(false);
            store.OnPurchaseDeferred += _ => EndPurchase(false);
            await store.Connect();
        }
        catch (Exception e) { Debug.LogWarning("Rune store unavailable. " + e.Message); }
    }

    private void FetchCatalog() => store.FetchProducts(new List<ProductDefinition> {
        new ProductDefinition(ProductId, ProductType.Consumable)
    });

    public Task<bool> BuyRunePack()
    {
        Product product = store?.GetProductById(ProductId);
        if (product == null || localizedPrice == null || purchase != null) return Task.FromResult(false);
        purchase = new TaskCompletionSource<bool>();
        Task<bool> result = purchase.Task;
        try { store.PurchaseProduct(product); }
        catch { EndPurchase(false); throw; }
        return result;
    }

    private void Deliver(PendingOrder order)
    {
        var items = order.CartOrdered.Items();
        if (items.Count != 1 || items[0].Product.definition.id != ProductId || string.IsNullOrEmpty(order.Info.Receipt))
        { EndPurchase(false); return; }
        bool saved = WitchCommerce.FulfillRunePack(order.Info.TransactionID, items[0].Quantity);
        if (saved) store.ConfirmPurchase(order);
        EndPurchase(saved);
    }

    private void EndPurchase(bool completed)
    {
        var request = purchase;
        purchase = null;
        request?.TrySetResult(completed);
    }

    private void InitializeAds()
    {
        if (!Advertisement.isSupported) return;
        if (Advertisement.isInitialized) LoadVideo();
        else Advertisement.Initialize(gameId, testAds, this);
    }

    private void LoadVideo()
    {
        if (adLoaded || adLoading || video != null) return;
        adLoading = true;
        Advertisement.Load(rewardedId, this);
    }

    private void Update()
    {
        if (Time.realtimeSinceStartup < retryAdAt) return;
        retryAdAt = float.PositiveInfinity;
        InitializeAds();
    }

    public Task<bool> ShowRewardedAd()
    {
        if (!RewardedAdAvailable) return Task.FromResult(false);
        video = new TaskCompletionSource<bool>();
        Task<bool> result = video.Task;
        adLoaded = false;
        try { Advertisement.Show(rewardedId, this); }
        catch { FinishVideo(false); throw; }
        return result;
    }

    public void OnInitializationComplete() => LoadVideo();
    public void OnInitializationFailed(UnityAdsInitializationError error, string message) =>
        retryAdAt = Time.realtimeSinceStartup + 30;
    public void OnUnityAdsAdLoaded(string unit) { if (unit == rewardedId) { adLoading = false; adLoaded = true; } }
    public void OnUnityAdsFailedToLoad(string unit, UnityAdsLoadError error, string message)
    {
        if (unit != rewardedId) return;
        adLoading = false;
        retryAdAt = Time.realtimeSinceStartup + 30;
    }
    public void OnUnityAdsShowStart(string unit) { }
    public void OnUnityAdsShowClick(string unit) { }
    public void OnUnityAdsShowComplete(string unit, UnityAdsShowCompletionState state)
    { if (unit == rewardedId) FinishVideo(state == UnityAdsShowCompletionState.COMPLETED); }
    public void OnUnityAdsShowFailure(string unit, UnityAdsShowError error, string message)
    { if (unit == rewardedId) FinishVideo(false); }
    private void FinishVideo(bool completed)
    {
        var request = video;
        video = null;
        request?.TrySetResult(completed);
        retryAdAt = Time.realtimeSinceStartup + 1;
    }

#if UNITY_EDITOR
    private sealed class EditorShop : IWitchCommerce
    {
        public bool RewardedAdAvailable => true;
        public string RunePackPrice => "Test purchase";
        public Task<bool> ShowRewardedAd() => Task.FromResult(UnityEditor.EditorUtility.DisplayDialog(
            "Rewarded video test", "Simulate the result of a video for this Editor session.", "Completed", "Skipped"));
        public Task<bool> BuyRunePack()
        {
            bool accept = UnityEditor.EditorUtility.DisplayDialog("Test purchase", "Add 100 test Runes? No payment will be taken.", "Add Runes", "Cancel");
            return Task.FromResult(accept && WitchCommerce.FulfillRunePack("editor-" + Guid.NewGuid().ToString("N")));
        }
    }
#endif
}
