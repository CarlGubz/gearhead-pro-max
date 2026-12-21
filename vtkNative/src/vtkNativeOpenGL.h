// Gearhead Mech Pro - based on code Copyright (C) 2016-2026 Matej Borovinsek (GPLv3)
//
// The check of the OpenGL the views need, made once with plain WGL before VTK creates a window.
#pragma once

#include <string>

namespace vtkn
{
    struct OpenGLSupport
    {
        bool Supported = false;
        std::string Description;
    };

    const OpenGLSupport& CheckOpenGL();
}
