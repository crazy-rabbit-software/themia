using Themia.Core.Model;
using Themia.Sdk.Faces;

namespace Themia.Sdk.WinUI.Faces;

/// <summary>[S-6583] The widget's alignment as a face's plan takes it.</summary>
public static class FaceAlign
{
    public static FacePlace Of(ContentAlign align) => align switch
    {
        ContentAlign.Center => FacePlace.Middle,
        ContentAlign.Right => FacePlace.End,
        _ => FacePlace.Start,
    };
}
