using System.Collections;
using System.Dynamic;

namespace SmartProcure.Shared.Extensions
{
    public static class ObjectExtensions
    {

        public static string ToQueryString(this object requestObject, string separator = ",")
        {
            if (requestObject == null)
                throw new ArgumentNullException("request");

            IDictionary<string, object> properties;
            if (requestObject is ExpandoObject expando)
            {
                properties = expando;
            }
            else
            {
                properties = requestObject.GetType().GetProperties().Where(x => x.CanRead).Where(x => x.GetValue(requestObject, null) != null)
                                       .ToDictionary(x => x.Name, x => x.GetValue(requestObject, null));
            }

            var propertyNames = properties.Where(x => !(x.Value is string) && x.Value is IEnumerable).Select(x => x.Key).ToList();

            foreach (var key in propertyNames)
            {
                var valueType = properties[key].GetType();
                var valueElemType = valueType.IsGenericType ? valueType.GetGenericArguments()[0] : valueType.GetElementType();

                if (valueElemType.IsPrimitive || valueElemType == typeof(string))
                {
                    var enumerable = properties[key] as IEnumerable;
                    properties[key] = string.Join(separator, enumerable.Cast<object>());
                }
            }

            return string.Join("&", properties.Select(x => string.Concat(Uri.EscapeDataString(x.Key), "=", Uri.EscapeDataString(x.Value.ToString()))));
        }
    }
}
