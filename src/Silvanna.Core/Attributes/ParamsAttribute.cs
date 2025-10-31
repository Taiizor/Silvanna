using System;

namespace Silvanna.Attributes
{
    /// <summary>
    /// Specifies a set of values for a benchmark parameter.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public class ParamsAttribute : Attribute
    {
        /// <summary>
        /// Gets the parameter values.
        /// </summary>
        public object[] Values { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParamsAttribute"/> class with parameter values.
        /// </summary>
        /// <param name="values">The parameter values to use in benchmarks.</param>
        public ParamsAttribute(params object[] values)
        {
            Values = values ?? throw new ArgumentNullException(nameof(values));
            if (values.Length == 0)
            {
                throw new ArgumentException("At least one value must be provided.", nameof(values));
            }
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="ParamsAttribute"/> class with a single value.
        /// </summary>
        /// <param name="value">The single parameter value.</param>
        public ParamsAttribute(object value)
        {
            Values = new[] { value ?? throw new ArgumentNullException(nameof(value)) };
        }
    }
}
