// --------------------------------------------------------------------------------------------------------------------
// <copyright file="DesignOnlyOptimizer.cs" company="Sundews">
// Copyright (c) Sundews. All rights reserved.
// Licensed under the MIT license. See LICENSE file in the project root for full license information.
// </copyright>
// --------------------------------------------------------------------------------------------------------------------

namespace CustomOptimizer;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Xml.Linq;
using Sundew.Xaml.Optimization;
using Sundew.Xaml.Optimization.Xml;

/// <summary>
/// Example implementation of a XAML optimizer that rewrites xaml, by removing the elements that are marked as being
/// design time only. An element opts in with the sxd:DesignOnly attribute, which the designer ignores through
/// mc:Ignorable, so the element shows up in the designer but never reaches the built application.
/// </summary>
public class DesignOnlyOptimizer : IXamlOptimizer
{
    private const string DesignNamespace = "http://sundew.dev/xaml/design";

    private static readonly XName DesignOnlyName = XName.Get("DesignOnly", DesignNamespace);

    /// <summary>
    /// Gets the list of platforms supported by this component.
    /// </summary>
    public IReadOnlyList<XamlPlatform> SupportedPlatforms => [XamlPlatform.WPF, XamlPlatform.Avalonia];

    /// <summary>
    /// Optimizes the specified XAML files asynchronously.
    /// </summary>
    /// <param name="xamlFiles">The xaml files.</param>
    /// <param name="xamlPlatformInfo">The xaml platform info.</param>
    /// <param name="projectInfo">The project info.</param>
    /// <returns>The optimization result.</returns>
    public ValueTask<OptimizationResult> OptimizeAsync(XamlFiles xamlFiles, XamlPlatformInfo xamlPlatformInfo, ProjectInfo projectInfo)
    {
        var xamlFileChanges = new List<XamlFileChange>();
        var xamlDiagnostics = new List<XamlDiagnostic>();
        foreach (var xamlFile in xamlFiles)
        {
            var designOnlyElements = xamlFile.Document.Descendants()
                .Where(IsDesignOnly)
                .ToArray();
            if (designOnlyElements.Length == 0)
            {
                continue;
            }

            foreach (var designOnlyElement in designOnlyElements)
            {
                designOnlyElement.Remove();
            }

            xamlFileChanges.Add(XamlFileChange.Update(xamlFile));
            xamlDiagnostics.Add(XamlDiagnostic.Warning(
                "DS0002",
                $"Removed {designOnlyElements.Length} design time only element(s) on platform: {xamlPlatformInfo.XamlPlatform}.",
                [],
                xamlFile.Reference.Path,
                1,
                1,
                1,
                1));
        }

        return OptimizationResult.From(xamlFileChanges, [], xamlDiagnostics);
    }

    private static bool IsDesignOnly(XElement element)
    {
        var designOnly = element.Attribute(DesignOnlyName);
        return designOnly != null && bool.TryParse(designOnly.Value, out var isDesignOnly) && isDesignOnly;
    }
}
