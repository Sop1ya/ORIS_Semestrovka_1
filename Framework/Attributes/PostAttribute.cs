using System;

namespace Semestrovka_1.Framework.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class PostAttribute : Attribute
    {
        public string Route { get; init; }
        public PostAttribute(string route)
        {
            Route = route;
        }
    }
}
