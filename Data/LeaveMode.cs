namespace WanderersInParties.Data;

// When a noble riding in a party leaves it. Same order as the MCM dropdown (MCM saves the index).
public enum LeaveMode
{
    Never = 0,
    NoFreeNobles = 1,
    NoFreeNoblesOrBetterCandidate = 2,
    Always = 3,
}
