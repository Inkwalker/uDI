using UnityEngine;
using uDI;

public class ExampleSceneService : ServiceBehaviour
{
    // Example service implementation

    // Services can have dependencies on other services
    [Inject] ExampleGlobalService globalService;

    // Services can use OnInjected() too
    protected override void OnInjected()
    {
        Debug.Log($"ExampleSceneService OnInjected() called, Global Service: {globalService}");
    }
}
