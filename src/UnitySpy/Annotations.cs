// BgTracker: stand-ins for the two JetBrains.Annotations attributes the upstream source uses, so it builds without that package.
namespace JetBrains.Annotations
{
    using System;

    [AttributeUsage(AttributeTargets.All)]
    internal sealed class PublicAPIAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.All)]
    internal sealed class NotNullAttribute : Attribute
    {
    }
}
