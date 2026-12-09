using System.ComponentModel;
using System.Linq.Expressions;
using System.Reflection;

namespace SkillDevelo.Common.Helpers
{
    /// <summary>
    /// object to get methods with [Description] attribute and allow to call them with some params.
    /// Methods signature should be "compatible" with <typeparamref name="TH"/>
    /// so it means: 
    ///  - no more parameters in method (? or set it to default)
    ///  - parameter Type can be inherited
    ///  - position should differ, but than will be found first param with right type
    /// result type of method/delegate
    ///  - if object, can be whatever, void or Task
    ///  - if async method is used, it is up to caller to await for Task
    /// </summary>
    public class RouteBinder<TH> where TH : Delegate
    {
        public IEnumerable<RouteInfo<TH>> GetRoutes<TC>(TC src, RouteBinderOptions? options = null) where TC : class
        {
            return GetRoutes(typeof(TC), options);
        }
        public IEnumerable<RouteInfo<TH>> GetRoutes(Type type, RouteBinderOptions? options = null)
        {
            if (options == null)
                options = new RouteBinderOptions();
            var flags = BindingFlags.Public | BindingFlags.Instance;
            if (!options.AllowParentMethods)
                flags |= BindingFlags.DeclaredOnly;
            if (options.AllowPrivateMethods)
                flags |= BindingFlags.NonPublic;
            if (options.AllowStaticMethods)
                flags |= BindingFlags.Static;
            var methods = type.GetMethods(flags);
            if (options.MethodNamePrefixNeeded != null)
                methods = methods.Where(m => m.Name.StartsWith(options.MethodNamePrefixNeeded)).ToArray();
            var result = new List<RouteInfo<TH>>();
            foreach (var method in methods)
            {
                var route = options.RouteGetter(method);
                if (route == null)
                    continue;
                if (options.RoutePrefixNeeded != null && !route.StartsWith(options.RoutePrefixNeeded))
                    continue;
                try
                {
                    var handler = CreateMethodInvoker(method);
                    result.Add(new RouteInfo<TH>(method, route, handler));
                }
                catch (InvalidOperationException)
                {
                    if (options.ThrowErrors) throw;
                }
            }
            return result;
        }

        public RouteInvoker<TH> CreateMethodInvoker(MethodInfo method)
        {
            var sourceHandler = typeof(TH);
            var invokeMethod = sourceHandler.GetMethod("Invoke");
            if (invokeMethod == null)
                throw new InvalidOperationException($"Delegate type '{sourceHandler.Name}' has no Invoke method");
            //check compatible result type
            if (invokeMethod.ReturnType != null)
            {
                if (method.ReturnType == null || !invokeMethod.ReturnType.IsAssignableFrom(method.ReturnType))
                    throw new InvalidOperationException($"Expected return type '{invokeMethod.ReturnType.Name}' on method '{method.Name}'");
            }
            //map source params to method params
            var srcArgs = invokeMethod.GetParameters().ToList();
            var methodArgs = method.GetParameters();
            var map = new List<ArgMap>();
            for (int i = 0; i < methodArgs.Length; i++)
            {
                var dstArg = methodArgs[i];
                //src->Base, dst->concrete
                var srcArg = srcArgs.FirstOrDefault(a => a.ParameterType.IsAssignableFrom(dstArg.ParameterType));
                if (srcArg == null && !dstArg.HasDefaultValue)
                    throw new InvalidOperationException($"Method '{method.Name}' argument '{dstArg.Name}' with type '{dstArg.ParameterType.Name}' cannot be bound.");
                srcArgs.Remove(srcArg!); //used
                map.Add(new ArgMap(i, srcArg, dstArg));
            }
            return CreateInvoker(invokeMethod, method, map, invokeMethod.ReturnType);
        }

        record ArgMap(int index, ParameterInfo? srcArg, ParameterInfo dstArg);
        private RouteInvoker<TH> CreateInvoker(MethodInfo srcMethod, MethodInfo callMethod, List<ArgMap> map, Type? returnType)
        {
            var srcParameters = new Dictionary<ParameterInfo, ParameterExpression>();
            foreach (var arg in srcMethod.GetParameters())
            {
                srcParameters.Add(arg, Expression.Parameter(arg.ParameterType, arg.Name));
            }
            var callArgs = new List<Expression>();
            foreach (var arg in map)
            {
                Expression expr = arg.srcArg == null ?
                    Expression.Convert(Expression.Constant(arg.dstArg.DefaultValue), arg.dstArg.ParameterType) :
                    Expression.Convert(srcParameters[arg.srcArg], arg.dstArg.ParameterType);
                callArgs.Add(expr);
            }

            var invoker = new RouteInvoker<TH>(callMethod, callArgs, srcParameters.Values.ToArray());
            return invoker;
        }
    }

    public class RouteBinderOptions
    {
        public bool AllowParentMethods { get; set; } = true;
        public bool AllowPrivateMethods { get; set; } = false;
        public bool AllowStaticMethods { get; set; } = false;
        public string? RoutePrefixNeeded { get; set; }
        public string? MethodNamePrefixNeeded { get; set; }
        //if false, invalid route is skipped when error (not ommited by RouteGetter)
        public bool ThrowErrors { get; set; } = true;
        public Func<MethodInfo, string?> RouteGetter { get; set; } = mi => mi.GetCustomAttribute<DescriptionAttribute>()?.Description;
    }

    public class RouteInvoker<TH>
    {
        private object? instance = default;
        private TH invoke;
        public RouteInvoker(MethodInfo callMethod,
            List<Expression> callArgs,
            ParameterExpression[] srcParameters)
        {
            var fi = GetType().GetField(nameof(instance), BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.GetField)!;
            var thisExpr = Expression.Field(Expression.Constant(this), fi);
            invoke = CreateCompiledHandler(thisExpr, callMethod, callArgs, srcParameters);
        }
        private TH CreateCompiledHandler(
            Expression thisExpr,
            MethodInfo callMethod,
            List<Expression> callArgs,
            ParameterExpression[] srcParameters)
        {
            Expression body;
            if (callMethod.IsStatic)
                body = Expression.Call(callMethod, callArgs);
            else
                body = Expression.Call(Expression.Convert(thisExpr, callMethod.DeclaringType!), callMethod, callArgs);
            if (callMethod.ReturnType == typeof(void))
                body = Expression.Block(body, Expression.Constant(null, typeof(object)));
            var lambda = Expression.Lambda<TH>(body, srcParameters);
            return lambda.Compile();
        }
        /// <summary>
        /// will change instance of "this" class and returns (always same) handler to invoke
        /// DO NOT CACHE IT, if you are not sure that "this" changes. ALWAYS USE THIS METHOD
        /// </summary>
        /// <remarks>
        /// If your handler returns Task, await it!
        /// or you can return object and test if it is Task or not
        /// Static methods can still be called with instance, or null if you are sure that it is static method
        /// </remarks>
        public TH With(object instance)
        {
            this.instance = instance;
            return invoke;
        }
    }
    public record RouteInfo<TH>(MethodInfo Method, string Route, RouteInvoker<TH> Invoker);


}
