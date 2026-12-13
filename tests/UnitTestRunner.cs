using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TestFixtureAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SetUpAttribute : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute
    {
    }

    public sealed class AssertionException : Exception
    {
        public AssertionException(string message) : base(message)
        {
        }
    }

    public class Constraint
    {
        private readonly string _kind;
        private readonly object _expected;
        private double _tolerance;
        private bool _hasTolerance;

        internal Constraint(string kind, object expected)
        {
            _kind = kind;
            _expected = expected;
            _tolerance = 0;
            _hasTolerance = false;
        }

        public Constraint Within(double tolerance)
        {
            _tolerance = tolerance;
            _hasTolerance = true;
            return this;
        }

        internal void Verify(object actual)
        {
            if (_kind == "True")
            {
                if (!(actual is bool) || !((bool)actual))
                    throw new AssertionException(string.Format("Expected True, but was {0}.", actual ?? "null"));
                return;
            }

            if (_kind == "False")
            {
                if (!(actual is bool) || ((bool)actual))
                    throw new AssertionException(string.Format("Expected False, but was {0}.", actual ?? "null"));
                return;
            }

            if (_hasTolerance)
            {
                double expectedDouble = Convert.ToDouble(_expected);
                double actualDouble = Convert.ToDouble(actual);
                if (Math.Abs(expectedDouble - actualDouble) > _tolerance)
                {
                    throw new AssertionException(string.Format(
                        "Expected {0} +/- {1}, but was {2}.", expectedDouble, _tolerance, actualDouble));
                }
                return;
            }

            if (!AreEqual(_expected, actual))
            {
                throw new AssertionException(string.Format(
                    "Expected <{0}>, but was <{1}>.", _expected ?? "null", actual ?? "null"));
            }
        }

        private static bool AreEqual(object expected, object actual)
        {
            if (ReferenceEquals(expected, actual))
                return true;
            if (expected == null || actual == null)
                return false;

            if (expected is IConvertible && actual is IConvertible && !(expected is string) && !(actual is string) && !(expected is bool) && !(actual is bool))
            {
                double d1 = Convert.ToDouble(expected);
                double d2 = Convert.ToDouble(actual);
                return d1.Equals(d2);
            }

            return expected.Equals(actual);
        }
    }

    public static class Is
    {
        public static Constraint True
        {
            get { return new Constraint("True", true); }
        }

        public static Constraint False
        {
            get { return new Constraint("False", false); }
        }

        public static Constraint EqualTo(object expected)
        {
            return new Constraint("EqualTo", expected);
        }
    }

    public static class Assert
    {
        public static void That(object actual, Constraint constraint)
        {
            if (constraint == null)
                throw new ArgumentNullException("constraint");
            constraint.Verify(actual);
        }

        public static TException Throws<TException>(Action code) where TException : Exception
        {
            if (code == null)
                throw new ArgumentNullException("code");

            try
            {
                code();
            }
            catch (TException ex)
            {
                return ex;
            }
            catch (Exception ex)
            {
                throw new AssertionException(string.Format(
                    "Expected {0}, but threw {1}: {2}", typeof(TException).Name, ex.GetType().Name, ex.Message));
            }

            throw new AssertionException(string.Format(
                "Expected {0}, but no exception was thrown.", typeof(TException).Name));
        }
    }
}

namespace POMODORO.PPMS.Tests.Runner
{
    internal static class UnitTestRunner
    {
        private static int Main()
        {
            int passed = 0;
            int failed = 0;

            Assembly asm = Assembly.GetExecutingAssembly();
            Type[] types = asm.GetTypes();
            Array.Sort(types, delegate(Type a, Type b) { return string.CompareOrdinal(a.FullName, b.FullName); });

            foreach (Type type in types)
            {
                if (type.GetCustomAttributes(typeof(TestFixtureAttribute), false).Length == 0)
                    continue;

                var setUpMethods = new List<MethodInfo>();
                var testMethods = new List<MethodInfo>();

                MethodInfo[] methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance);
                foreach (MethodInfo method in methods)
                {
                    if (method.GetCustomAttributes(typeof(SetUpAttribute), false).Length > 0)
                        setUpMethods.Add(method);
                    if (method.GetCustomAttributes(typeof(TestAttribute), false).Length > 0)
                        testMethods.Add(method);
                }

                testMethods.Sort(delegate(MethodInfo a, MethodInfo b) { return string.CompareOrdinal(a.Name, b.Name); });

                foreach (MethodInfo testMethod in testMethods)
                {
                    string testName = type.Name + "." + testMethod.Name;
                    try
                    {
                        object instance = Activator.CreateInstance(type);
                        foreach (MethodInfo setUp in setUpMethods)
                            setUp.Invoke(instance, null);

                        testMethod.Invoke(instance, null);
                        passed++;
                        Console.WriteLine("PASS: " + testName);
                    }
                    catch (TargetInvocationException tie)
                    {
                        failed++;
                        Exception inner = tie.InnerException ?? tie;
                        Console.WriteLine("FAIL: " + testName + " -> " + inner.Message);
                    }
                    catch (Exception ex)
                    {
                        failed++;
                        Console.WriteLine("FAIL: " + testName + " -> " + ex.Message);
                    }
                }
            }

            Console.WriteLine();
            Console.WriteLine(string.Format("RESULT: {0} passed, {1} failed", passed, failed));
            return failed == 0 ? 0 : 1;
        }
    }
}
