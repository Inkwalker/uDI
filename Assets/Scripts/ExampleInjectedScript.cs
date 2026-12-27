using UnityEngine;
using uDI;

public class ExampleInjectedScript : InjectableBehaviour
{
    // Global service injection:
    [Inject] ExampleSceneService sceneService;
    [Inject] ExampleGlobalService globalService;

    // Relative injection:
    [InjectSelf] Transform myTransform;
    [InjectSelf(Optional = true)] SpriteRenderer optionalSprite;
    [InjectParent] SpriteRenderer parentSprite;
    [InjectChild] SpriteRenderer[] childrenSprites;

    // Called once, right after the fields above have been injected
    protected override void OnInjected()
    {
        Debug.Log("ExampleInjectedScript OnInjected() called");
        Debug.Log($"Scene Service: {sceneService}");
        Debug.Log($"Global Service: {globalService}");
        Debug.Log($"My Transform: {myTransform}");
        Debug.Log($"Optional Sprite: {optionalSprite}");
        Debug.Log($"Parent Sprite: {parentSprite}");
        Debug.Log($"Children Sprites: {childrenSprites.Length}");
    }
}
