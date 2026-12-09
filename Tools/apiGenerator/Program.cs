using Microsoft.AspNetCore.Mvc;
using SkillAsistent.Api.Controllers;
using SkillAsistent.Api.Model;
using SkillAsistent.Web.Model.MQ;
using System.Reflection;
using TypeGen;
using TypeGen.Generators;
using TypeGen.Generators.Reflection;

namespace ApiGenerator
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                //TestN();
                //TestRA();
                var target = args.FirstOrDefault();
                if (target == null || !Directory.Exists(target))
                    throw new Exception("Specify target folder as command argument");
                Console.WriteLine($"Generating to {Path.GetFullPath(target)}");
                var apiGen = new TsApiGenerator() { Folder = target };
                var controllers = typeof(AdminController)
                    .NamespaceTypes(childNamespaces: true)
                    .Where(t => typeof(ControllerBase).IsAssignableFrom(t))                    
                    .ToArray();
                var modelTypes = typeof(UserModel).NamespaceTypes(childNamespaces: true)
                    .Where(t => t.Namespace != typeof(GlobalMessageQueues).Namespace)
                    .ToArray();
                apiGen.Generate(controllers, modelTypes);
            }
            catch (ApplicationException aex)
            {
                Console.Error.WriteLine(aex.Message);
                Environment.Exit(1);
                return;
            }
        }

        [Route("42")]
        private static void TestRA()
        {
            var mi = typeof(Program).GetMethod(nameof(TestRA), BindingFlags.Static | BindingFlags.NonPublic)!;
            var name = "Microsoft.AspNetCore.Mvc.RouteAttribute";
            var at1 = mi.GetCustomAttributeByName(name);
            Console.WriteLine($"{(at1 == null ? "[!!!]" : "")}{at1}");
            var at2 = mi.GetCustomAttributesDataByName(name).FirstOrDefault();
            Console.WriteLine($"{(at2 == null ? "[!!!]" : "")}{at2}");
            Console.WriteLine(at2.NamedArguments);
            //var at3 = mi.GetCustomAttributesDataByName(name).FirstOrDefault();
        }
        public class RouteAtWrap : ReflectionAdhocWrap
        {
            public RouteAtWrap() : base("Microsoft.AspNetCore.Mvc.RouteAttribute") { }
            public string Prefix { get; set; }
        }
        private static void TestN()
        {
            void test(PropertyInfo pi, bool expected)
            {
                var n = pi.PropertyType.IsPureNullable(out _) || pi.HasNullability();
                if (expected != n) Console.Write("[!!!]");
                Console.WriteLine($"Nullability of {pi.DeclaringType.Name}.{pi.Name}: {n}");
            }
            test(typeof(TestAllNullClass).GetProperty(nameof(TestAllNullClass.S1)), true);
            test(typeof(TestNullClass).GetProperty(nameof(TestNullClass.NullableStr)), true);
            test(typeof(TestNullClass).GetProperty(nameof(TestNullClass.NotNullableStr)), false);
            test(typeof(TestNullClass).GetProperty(nameof(TestNullClass.NullableInt)), true);
            test(typeof(TestNullClass).GetProperty(nameof(TestNullClass.NotNullableInt)), false);
        }


        /*
        private static Type LoadTypeFrom(string assemblyPath, string typeName)
        {
            var a = Assembly.LoadFrom(assemblyPath);
            if (a == null)
                throw new ApplicationException($"Cannot load assembly {assemblyPath}");
            //AppDomain.CurrentDomain.AssemblyResolve += CurrentDomain_AssemblyResolve;
            var t = a.GetType(typeName, throwOnError: true);
            if (t == null)
                throw new ApplicationException($"Cannot find type {typeName} in assembly {assemblyPath}");
            return t;
        }
        */
        //private static Assembly CurrentDomain_AssemblyResolve(object sender, ResolveEventArgs args)
        //{
        //    var path = args.RequestingAssembly.Location;
        //    return Assembly.LoadFrom
        //}
    }

    public class TestAllNullClass
    {
        public string? S1 { get; set; }
        public string? S2 { get; set; }
    }

    public class TestNullClass
    {
        public string? NullableStr { get; set; }
        public string NotNullableStr { get; set; }
        public int? NullableInt { get; set; }
        public int NotNullableInt { get; set; }

    }

}
