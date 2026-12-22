namespace LamsatBeauty.Api.Models;

// A catalog design is a piece executed before and available to make again on order.
// There is no stock: every order is produced after the deposit is confirmed.
public enum DesignStatus
{
    Available = 1,   // shown in the shop, can be ordered
    Hidden = 2,      // draft / not shown
    Archived = 3     // no longer offered
}

public enum OrderType
{
    CatalogDesign = 1,  // order of a ready design from the catalog
    CustomDesign = 2    // converted from an accepted custom request
}

public enum OrderStatus
{
    PendingConfirmation = 1, // waiting for the owner to confirm contact
    AwaitingDeposit = 2,     // confirmed, waiting for the deposit
    InProduction = 3,        // deposit confirmed, piece is being made
    ReadyForDelivery = 4,
    Delivered = 5,
    Cancelled = 6
}

public enum CustomRequestStatus
{
    New = 1,
    Contacted = 2,
    Quoted = 3,        // price and production time sent to the customer
    Accepted = 4,      // customer accepted, converted to an order
    Rejected = 5,
    Withdrawn = 6
}

public enum PaymentMethod
{
    VodafoneCash = 1,
    InstaPay = 2,
    CashOnDelivery = 3, // remaining balance only
    Cash = 4
}

public enum PaymentKind
{
    Deposit = 1,
    Balance = 2,
    Refund = 3
}

public enum PaymentStatus
{
    Pending = 1,    // customer says they paid, owner has not verified yet
    Confirmed = 2,  // owner verified the transfer / received the cash
    Rejected = 3
}
