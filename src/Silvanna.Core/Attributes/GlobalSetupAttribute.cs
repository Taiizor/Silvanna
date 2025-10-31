using System;

namespace Silvanna.Attributes
{
    /// <summary>
    /// Marks a method to be executed once before all benchmarks in the class.
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    public class GlobalSetupAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets the target benchmark method name. If null, applies to all benchmarks.
        /// </summary>
        public string? Target { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="GlobalSetupAttribute"/> class.
        /// </summary>
        public GlobalSetupAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="GlobalSetupAttribute"/> class with a target.
        /// </summary>
        /// <param name="target">The target benchmark method name.</param>
        public GlobalSetupAttribute(string target)
        {
            Target = target;
        }
    }
}
