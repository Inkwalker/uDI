namespace uDI.Demo.Tests
{
    /// <summary>Depends on <see cref="LinkedServiceA"/>, which depends on it in turn. Used by LinkedServices.unity.</summary>
    public sealed class LinkedServiceB : ServiceBehaviour
    {
        [Inject] public LinkedServiceA Other;
    }
}
