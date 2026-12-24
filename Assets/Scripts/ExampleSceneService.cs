using uDI;

public class ExampleSceneService : ServiceBehaviour
{
    // Example service implementation

    // Services can have dependencies on other services
    [Inject] ExampleGlobalService globalService;
}
