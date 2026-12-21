// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinšek (GPLv3)
//
// Licensed under the terms defined in the LICENSE file located in the root directory of this source code.
//
// Source code: https://github.com/CarlGubz/gearhead-pro-max
//
// Contributors:

namespace GearheadMechPro
{
    // The section view for the web front (web_app action 'section'): the plane the Section View dialog of the
    // desktop sets, with the colors, hatch and element-wise cut the user chose there kept as they are.
    public partial class Controller
    {
        public void SetAutomationSectionView(double[] point, double[] normal)
        {
            if (IsSectionViewActive())
                UpdateSectionView(point, normal, _sectionViews.LightenColors, _sectionViews.SectionColor,
                                  _sectionViews.ElementWise, _sectionViews.Hatch);
            else
                CreateSectionView(point, normal, _sectionViews.LightenColors, _sectionViews.SectionColor,
                                  _sectionViews.ElementWise, _sectionViews.Hatch);
        }
        // The plane of the section view: point and normal, or null when there is none
        public double[][] GetAutomationSectionView()
        {
            if (!IsSectionViewActive()) return null;
            Octree.Plane plane = GetSectionViewPlane();
            if (plane == null) return null;
            return new double[][] { plane.Point.Coor, plane.Normal.Coor };
        }
        // Where the section view starts: the middle of what is shown, cut across the viewing direction
        public double[][] GetAutomationDefaultSectionView()
        {
            return new double[][] { GetSectionViewBBCenter().Coor, GetDefaultSectionViewNormal() };
        }
    }
}
