using System;

namespace Silvanna.Attributes
{
    /// <summary>
    /// Marks a class as containing benchmark methods.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
    public class SimpleBenchmarkAttribute : Attribute
    {
        /// <summary>
        /// Gets or sets the name of the benchmark suite.
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// Gets or sets whether to skip this benchmark suite.
        /// </summary>
        public bool Skip { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="SimpleBenchmarkAttribute"/> class.
        /// </summary>
        public SimpleBenchmarkAttribute()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SimpleBenchmarkAttribute"/> class with a name.
        /// </summary>
        /// <param name="name">The name of the benchmark suite.</param>
        public SimpleBenchmarkAttribute(string name)
        {
            Name = name;
        }
    }
}
