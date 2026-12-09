using System.Collections.Concurrent;
using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace Yuzu.Common.Csv
{
    internal class ColumnMapCache
    {
        public static Dictionary<string, ColumnMap<T>> GetMap<T>(
            Func<PropertyInfo, ColumnConverter> getConverter)
        {
            var r = _typeMapChache.GetOrAdd(typeof(T), (type) => CreateMap<T>(getConverter));
            return (Dictionary<string, ColumnMap<T>>)r;
        }

        private static ConcurrentDictionary<Type, object> _typeMapChache = new();
        private static Dictionary<string, ColumnMap<T>> CreateMap<T>(Func<PropertyInfo, ColumnConverter> getConverter)
        {
            Type type = typeof(T);
            var props = type.GetProperties();
            return props.ToDictionary(p => p.Name, p => CreatePropertyMap<T>(p, getConverter));
        }
        private static ColumnMap<T> CreatePropertyMap<T>(PropertyInfo p, Func<PropertyInfo, ColumnConverter> getConverter)
        {            
            //todo: convert string<->prop
            var c = getConverter(p);
            if (c == default && p.PropertyType != typeof(string))
            {
                //TODO:use some default converter 
              /*var c = TypeDescriptor.GetConverter(typeof(int));
                c.CanConvertFrom(typeof(string));
                c.CanConvertTo(typeof(string));
                c.ConvertFromString()
                c.ConvertToString()
                */
                throw new InvalidOperationException($"No converter for property {p.DeclaringType.Name}.{p.Name} of type {p.PropertyType.Name}");
            }
            // Func<item:T, string> getValue = convertToString(item.{property})
            var getArgItem = Expression.Parameter(typeof(T), "item");
            Expression getBody = Expression.Property(getArgItem, p); //type: PropertyType
            if (c != default) //else already string
            {
                getBody = ApplyExpression(getBody, c.toString);
            }
            var getValueLambda = Expression.Lambda<Func<T, string>>(getBody, getArgItem);
            Func<T, string> getValue = getValueLambda.Compile();

            // Action<item:T,value:string> setValue = item.{property}= convertFromString(value)
            var setArgItem = Expression.Parameter(typeof(T), "item");
            var setArgValue = Expression.Parameter(typeof(string), "value");
            Expression setBody = setArgValue;
            if (c != default)
            {
                setBody = ApplyExpression(setBody, c.fromString);
            }
            setBody = Expression.Assign(Expression.Property(setArgItem, p), setBody);
            var setValueLamda = Expression.Lambda<Action<T, string>>(setBody, setArgItem, setArgValue);
            Action<T, string> setValue = setValueLamda.Compile();
            return new ColumnMap<T>(p.Name, getValue, setValue);
        }

        private static Expression ApplyExpression(Expression expr, LambdaExpression convert)
        {
            throw new NotImplementedException();
        }
    }
    public record struct ColumnConverter(
        Expression<Func<string, object>> fromString,
        Expression<Func<object, string>> toString
    )
    {
        public static ColumnConverter From<T>(
            Expression<Func<string, T>> fromString,
            Expression<Func<T, string>> toString)
        {
            // (s:string)=>T ---> (T)fromString(s)
            var objFromString = Expression.Lambda<Func<string, object>>(
                Expression.Convert(fromString.Body, typeof(T)), fromString.Parameters /*string*/);

            // (value:T)=>string ---> toString((object)value)
            var valueArg = Expression.Parameter(typeof(T), "value");
            var body = Expression.Invoke(toString, valueArg);
            var objToString = Expression.Lambda<Func<object, string>>(body, valueArg);
            return new ColumnConverter(objFromString, objToString);
        }
    }

    public record struct ColumnMap<T>(
        string Name,
        Func<T, string> GetValue,
        Action<T, string> SetValue
    );

}