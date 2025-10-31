using Silvanna.Attributes;
using System.Reflection;

namespace Silvanna.Core.Engine
{
    /// <summary>
    /// Contains information about a benchmark method.
    /// </summary>
    public class BenchmarkInfo
    {
        /// <summary>
        /// Gets the method info of the benchmark.
        /// </summary>
        public MethodInfo Method { get; }

        /// <summary>
        /// Gets the type containing the benchmark.
        /// </summary>
        public Type Type { get; }

        /// <summary>
        /// Gets the benchmark attribute.
        /// </summary>
        public BenchmarkAttribute Attribute { get; }

        /// <summary>
        /// Gets the name of the benchmark.
        /// </summary>
        public string Name => Attribute.Description ?? Method.Name;

        /// <summary>
        /// Gets a value indicating whether this is a baseline benchmark.
        /// </summary>
        public bool IsBaseline => Attribute.Baseline;

        /// <summary>
        /// Gets the operations per invoke count.
        /// </summary>
        public long OperationsPerInvoke => Attribute.OperationsPerInvoke;

        /// <summary>
        /// Gets the setup method if any.
        /// </summary>
        public MethodInfo? SetupMethod { get; set; }

        /// <summary>
        /// Gets the cleanup method if any.
        /// </summary>
        public MethodInfo? CleanupMethod { get; set; }

        /// <summary>
        /// Gets the parameter sets for this benchmark.
        /// </summary>
        public List<ParameterSet> ParameterSets { get; set; } = [];

        /// <summary>
        /// Initializes a new instance of the <see cref="BenchmarkInfo"/> class.
        /// </summary>
        public BenchmarkInfo(Type type, MethodInfo method, BenchmarkAttribute attribute)
        {
            Type = type ?? throw new ArgumentNullException(nameof(type));
            Method = method ?? throw new ArgumentNullException(nameof(method));
            Attribute = attribute ?? throw new ArgumentNullException(nameof(attribute));
        }

        /// <summary>
        /// Creates an instance of the benchmark class.
        /// </summary>
        public object CreateInstance()
        {
            return Activator.CreateInstance(Type)
                ?? throw new InvalidOperationException($"Failed to create instance of {Type.Name}");
        }

        /// <summary>
        /// Invokes the benchmark method.
        /// </summary>
        public object? Invoke(object instance)
        {
            return Method.Invoke(instance, null);
        }

        /// <summary>
        /// Invokes the setup method if present.
        /// </summary>
        public void InvokeSetup(object instance)
        {
            SetupMethod?.Invoke(instance, null);
        }

        /// <summary>
        /// Invokes the cleanup method if present.
        /// </summary>
        public void InvokeCleanup(object instance)
        {
            CleanupMethod?.Invoke(instance, null);
        }
    }

    /// <summary>
    /// Represents a set of parameter values for a benchmark.
    /// </summary>
    public class ParameterSet
    {
        /// <summary>
        /// Gets the parameter values keyed by property/field name.
        /// </summary>
        public Dictionary<string, object?> Values { get; } = [];

        /// <summary>
        /// Gets the display name for this parameter set.
        /// </summary>
        public string DisplayName
        {
            get
            {
                if (Values.Count == 0)
                {
                    return "Default";
                }

                IEnumerable<string> parts = Values.Select(kvp => $"{kvp.Key}={kvp.Value}");
                return string.Join(", ", parts);
            }
        }

        /// <summary>
        /// Applies the parameter values to an instance.
        /// </summary>
        public void Apply(object instance, Type type)
        {
            foreach (KeyValuePair<string, object?> kvp in Values)
            {
                string name = kvp.Key;
                object? value = kvp.Value;

                PropertyInfo property = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance);
                if (property != null)
                {
                    property.SetValue(instance, value);
                }

                FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance);
                if (field != null)
                {
                    field.SetValue(instance, value);
                }
            }
        }
    }
}
