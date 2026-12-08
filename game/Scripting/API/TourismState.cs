namespace ProjectH.Scripting.API;

/// <summary>
/// Spec 048: the visitors the city receives, its attractions and hotels, and the marketing campaigns running (A2 to A5).
/// The month step (item V, M0) sets the computed values; the script methods of the Tourism module change the counts and
/// start campaigns; the host may set the counts. new CityState(): no attraction, hotel or campaign, every value 0.
/// Contract written by the qa-agent at RED: plain values where the spec's Contract names a value, stubs where a rule lives.
/// </summary>
public sealed class TourismState
{
    /// <summary>Attractions (building_count).</summary>
    public int BuildingCount { get; set; }

    /// <summary>Hotels (hotel_count).</summary>
    public int HotelCount { get; set; }

    /// <summary>A3: tourists who came this month, organic + min(paid + attraction, beds) (tourists).</summary>
    public int Tourists { get; set; }

    /// <summary>A3: organic + paid + attraction tourists, before the bed cap (potential_tourists).</summary>
    public int PotentialTourists { get; set; }

    /// <summary>A3: day visitors drawn by the city itself (organic_tourists).</summary>
    public int OrganicTourists { get; set; }

    /// <summary>A3: tourists brought by the campaigns running this month (paid_tourists).</summary>
    public int PaidTourists { get; set; }

    /// <summary>A3: tourists drawn by the attractions (attraction_tourists).</summary>
    public int AttractionTourists { get; set; }

    /// <summary>A3: hotel beds this month (beds).</summary>
    public int Beds { get; set; }

    /// <summary>A3: tourists x SpendPerTourist, added to Economy.income at M7 (revenue).</summary>
    public double Revenue { get; set; }

    /// <summary>A3: 100 x tourists / Population.count, 0 with no people (crowding).</summary>
    public double Crowding { get; set; }

    /// <summary>A3: happiness points lost to crowding (happiness_penalty).</summary>
    public double HappinessPenalty { get; set; }

    /// <summary>A3, B3: how hard attractions and hotels work, Capacity x Utilities.supply / 100 (capacity).</summary>
    public double Capacity { get; set; }

    /// <summary>A5: the campaigns running, those started since the last month step included.</summary>
    public List<TourismCampaign> Campaigns { get; } = new();

    /// <summary>A3: the number of campaigns (campaign_count), read-only.</summary>
    public int CampaignCount => throw new NotImplementedException();

    /// <summary>A3: money charged this month for the campaigns started since the last month step (campaign_spending).</summary>
    public double CampaignSpending { get; set; }

    /// <summary>A5 (hidden from scripts): the values of the campaigns started since the last month step.</summary>
    public double PendingCampaignCost { get; set; }
}

/// <summary>Spec 048 A5: one marketing campaign. Contract written by the qa-agent at RED.</summary>
public sealed class TourismCampaign
{
    /// <summary>What it brings in its first month, floor(value / CampaignCostPerTourist), at most int.MaxValue.</summary>
    public int TouristsPerMonth { get; set; }

    /// <summary>Month steps it still runs, CampaignMonths when it starts.</summary>
    public int MonthsLeft { get; set; }
}
