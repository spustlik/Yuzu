using System.Collections.Concurrent;
using System.Linq.Expressions;

namespace SkillDevelo.Common.Helpers
{

    public static class Assigner
    {
        private static ConcurrentDictionary<Type, AssignerData> _cache = new ConcurrentDictionary<Type, AssignerData>();
        /// <summary>
        /// assigns all properties from one instance to another and returns target object
        /// </summary>
        /// <remarks>
        /// suitable for shallow "cloning" objects to its copy or inherited objects
        /// warning: source always overwrites target
        /// </remarks>
        public static TR Assign<TR, TS>(TR target, TS source) where TR : TS
        {
            var assigner = _cache.GetOrAdd(typeof(TS), (t) => CreateAssigner<TS>());
            assigner.CopyProperties(target, source);
            return target;
        }

        public static TR Assign<TR, TS1, TS2>(TR target, TS1 source1, TS2 source2)
            where TR : TS1
            where TS1 : TS2
        {
            Assign(source1, source2);
            Assign(target, source1);
            return target;
        }

        private static AssignerData CreateAssigner<T>()
        {
            var props = typeof(T).GetProperties();
            var ptarget = Expression.Parameter(typeof(T), "target");
            var psource = Expression.Parameter(typeof(T), "source");
            var assigns = new List<Expression>();
            foreach (var prop in props)
            {
                if (!prop.CanRead || !prop.CanWrite)
                    continue;
                assigns.Add(Expression.Assign(
                    Expression.Property(ptarget, prop),
                    Expression.Property(psource, prop)
                    ));
            }
            var body = Expression.Block(assigns);
            var lambda = Expression.Lambda<Action<T, T>>(body, ptarget, psource);
            var compiled = lambda.Compile();
            var result = new AssignerData() { CopyProperties = (t, s) => compiled((T)t, (T)s) };
            return result;
        }
        class AssignerData
        {
            public Action<object, object> CopyProperties;
        }
    }
}
