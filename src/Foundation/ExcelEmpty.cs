using System;
using System.Reflection;

namespace ExcelFormulaLabs.Foundation
{
    /// <summary>
    /// Sentinel type representing an Excel empty cell.
    /// Distinct from <c>null</c> (no value), <see cref="System.DBNull"/> (database null),
    /// and <c>""</c> (empty string).
    /// </summary>
    /// <remarks>
    /// In VBA, <c>Empty</c> is a first-class variant subtype. It is the default
    /// value of an uninitialised Variant. An empty worksheet cell also returns
    /// <c>Empty</c> when its <c>.Value</c> is read.
    ///
    /// <see cref="ElementWiseMapper"/> propagates <see cref="ExcelEmpty"/> values
    /// through unchanged — an empty input cell produces an empty output cell.
    /// <see cref="InputNormalizer"/> recognises <see cref="ExcelEmpty"/> and
    /// converts it to default values (<c>""</c>, <c>0</c>, <c>false</c>) when
    /// type coercion is requested.
    /// </remarks>
    public sealed class ExcelEmpty
    {
        /// <summary>The single canonical instance.</summary>
        public static readonly ExcelEmpty Value = new ExcelEmpty();

        /// <summary>
        /// Excel-DNA's real empty sentinel when ExcelDna.Integration is loadable.
        /// Foundation deliberately has no compile-time ExcelDna dependency, but a
        /// custom Foundation.ExcelEmpty is not on Excel-DNA's marshalling allow-list
        /// and renders as #NUM! at the top level. Resolve the real sentinel once
        /// via reflection and fall back to Value for standalone Foundation callers.
        /// </summary>
        internal static readonly object ExcelDnaValue = ResolveExcelDnaValue();

        private static object ResolveExcelDnaValue()
        {
            try
            {
                Type? type = null;
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    type = assembly.GetType("ExcelDna.Integration.ExcelEmpty", throwOnError: false);
                    if (type != null) break;
                }
                type ??= Type.GetType("ExcelDna.Integration.ExcelEmpty, ExcelDna.Integration", throwOnError: false);
                if (type != null)
                {
                    var field = type.GetField("Value", BindingFlags.Public | BindingFlags.Static);
                    if (field != null) return field.GetValue(null) ?? Value;
                    var property = type.GetProperty("Value", BindingFlags.Public | BindingFlags.Static);
                    if (property != null) return property.GetValue(null) ?? Value;
                }
            }
            catch (Exception ex) when (ExceptionFilters.IsCatchable(ex))
            {
                // Standalone Foundation (or a reflection-unfriendly host): preserve the
                // Foundation sentinel rather than letting unmarshalling fail at runtime.
            }
            return Value;
        }

        private ExcelEmpty() { }

        /// <summary>Returns "Empty".</summary>
        public override string ToString() => "Empty";

        /// <summary>All ExcelEmpty instances are equal by reference.</summary>
        public override bool Equals(object? obj) =>
            ReferenceEquals(this, obj);

        /// <inheritdoc/>
        public override int GetHashCode() => 0;
    }
}
