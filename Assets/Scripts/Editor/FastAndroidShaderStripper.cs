#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor.Build;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace SpaceKitchen.Editor
{
    /// <summary>
    /// Strips unused 3D Lit URP shaders and heavy TextMeshPro 3D shader variants during builds
    /// so Android APK/AAB builds finish in seconds rather than compiling billions of 3D lighting variants.
    /// </summary>
    public class FastAndroidShaderStripper : IPreprocessShaders, IPreprocessComputeShaders
    {
        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> data)
        {
            if (shader == null || data == null || data.Count == 0) return;

            string shaderName = shader.name;

            // Strip 3D URP Lit / Terrain / Surface shaders completely (this is a pure 2D game)
            if (shaderName.Contains("TMP_SDF-URP Lit") ||
                shaderName.Contains("TMP_SDF-Surface") ||
                shaderName.Contains("SpaceWarp") ||
                shaderName == "Universal Render Pipeline/Lit" ||
                shaderName == "Universal Render Pipeline/Simple Lit" ||
                shaderName == "Universal Render Pipeline/Complex Lit" ||
                shaderName == "Universal Render Pipeline/Baked Lit" ||
                shaderName.StartsWith("Universal Render Pipeline/Terrain") ||
                shaderName.StartsWith("Universal Render Pipeline/Nature") ||
                shaderName.StartsWith("Universal Render Pipeline/Particles/Lit") ||
                shaderName.StartsWith("Universal Render Pipeline/Particles/Simple Lit"))
            {
                data.Clear();
                return;
            }
        }

        public void OnProcessComputeShader(ComputeShader shader, string kernelName, IList<ShaderCompilerData> data)
        {
            if (shader == null || data == null || data.Count == 0) return;

            // Strip any leftover AI/Sentis or 3D GI compute shaders not needed in 2D mobile
            string name = shader.name;
            if (name.Contains("Conv") || name.Contains("Dense") || name.Contains("Reduction") || name.Contains("Broadcast"))
            {
                data.Clear();
            }
        }
    }
}
#endif
