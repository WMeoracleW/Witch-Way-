using System;
using System.Threading.Tasks;

public enum WitchAdReward { Runes, Undo, Hint }

public interface IWitchCommerce
{
    bool RewardedAdAvailable { get; }
    string RunePackPrice { get; }
    Task<bool> ShowRewardedAd();
    Task<bool> BuyRunePack();
}

public static class WitchCommerce
{
    public const string RunePackProduct = "witchway_runes_100";
    public static IWitchCommerce Provider { get; set; }

    public static bool FulfillRunePack(string transactionId, int count = 1) =>
        count > 0 && count <= int.MaxValue / 100 &&
        BoosterInventory.FulfillRunePurchase(transactionId, count * 100);
}
