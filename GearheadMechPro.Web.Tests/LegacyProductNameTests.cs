// Gearhead Mech Pro Web - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)

using CaeGlobals;
using Xunit;

namespace GearheadMechPro.Web.Tests;

/// <summary>The type names in model files of former versions, which the worker must still find.</summary>
public class LegacyProductNameTests
{
    [Theory]
    [InlineData("PrePoMax.Commands.CClear, PrePoMax", "GearheadMechPro.Commands.CClear, GearheadMechPro")]
    [InlineData("GearheadProMax.Commands.CClear, GearheadProMax", "GearheadMechPro.Commands.CClear, GearheadMechPro")]
    [InlineData("GearheadMechPro.X, GearheadMechPro, Version=3.1.4.0, Culture=neutral, PublicKeyToken=null", "GearheadMechPro.X, GearheadMechPro")]
    [InlineData("PrePoMax.X, PrePoMax, Version=2.0.0.0, Culture=neutral, PublicKeyToken=null", "GearheadMechPro.X, GearheadMechPro")]
    public void A_former_name_and_its_version_are_mapped_to_this_application(string stored, string expected)
    {
        Assert.Equal(expected, LegacyProductName.Map(stored));
    }

    [Theory]
    [InlineData("System.String, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089")]
    [InlineData("CaeMesh.FeMesh, CaeMesh, Version=1.0.0.0")]
    [InlineData("MyPrePoMaxTools.X")]
    [InlineData("")]
    [InlineData(null)]
    public void Any_other_name_is_left_alone(string? name)
    {
        Assert.Equal(name, LegacyProductName.Map(name!));
    }
}
