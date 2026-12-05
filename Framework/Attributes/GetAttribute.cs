using System;

namespace Semestrovka_1.Framework.Attributes
{
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class GetAttribute : Attribute
    {
        public string Route { get; init; }
        public GetAttribute(string route)
        {
            Route = route;
        }
    }
}