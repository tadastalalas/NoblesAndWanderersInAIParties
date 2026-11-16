namespace WanderersInParties.Data;

// When a joining noble takes over party leadership. Same order as the MCM dropdown (MCM saves the index).
public enum SwapMode
{
    Never = 0,
    CommandThenAge = 1,
    AgeThenCommand = 2,
}
