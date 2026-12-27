namespace uDI.Demo.Tests
{
    /// <summary>Depends on <see cref="LinkedServiceB"/>, which depends on it in turn. Used by LinkedServices.unity.</summary>
    public sealed class LinkedServiceA : ServiceBehaviour
    {
        [Inject] public LinkedServiceB Other;
    }
}
