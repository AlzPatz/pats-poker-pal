namespace PatsPokerPal.Engine;

/// <summary>
/// The canonical ranks of one rank class, in the legacy build order:
/// four of a kind q,q,q,q,k; full house t,t,t,p,p; three of a kind t,t,t,k1,k2;
/// two pair h,h,l,l,k; pair p,p,k1,k2,k3; flush and high card descending;
/// straights high..low, with the wheel stored as 5,4,3,2,14 so <see cref="R1"/> is the high card.
/// </summary>
public readonly record struct HandDescriptor(HandCategory Category, byte R1, byte R2, byte R3, byte R4, byte R5);
