using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Versión web para itch.io (idea 9).
// Menú: Entre Dos Mons > 6. Crear versión web (itch.io)
//   1) Pone los ajustes de WebGL que funcionan en itch.io (compresión Gzip SIN "Decompression Fallback",
//      porque itch.io detecta el gzip y pone él la cabecera; quitar código del motor que no se usa; 960×540).
//   2) Compila el juego en la carpeta Builds/WebGL.
//   3) Crea Builds/EntreDosMundos_web.zip con el index.html en la raíz, listo para subir a itch.io.
// Si en itch.io sale el error rojo "Unable to parse ... .gz", usa el menú "6b" (sin compresión) y vuelve a subirlo.
public static class WebBuild
{
    const string OutDir = "Builds/WebGL";
    const string ZipPath = "Builds/EntreDosMundos_web.zip";

    [MenuItem("Entre Dos Mons/6. Crear versión web (itch.io)")]
    public static void Build() => BuildWeb(WebGLCompressionFormat.Gzip);

    [MenuItem("Entre Dos Mons/6b. Crear versión web sin compresión (si itch.io da error)")]
    public static void BuildUncompressed() => BuildWeb(WebGLCompressionFormat.Disabled);

    static void BuildWeb(WebGLCompressionFormat compression)
    {
        if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
        {
            EditorUtility.DisplayDialog("Versión web",
                "Falta el módulo \"Web Build Support\".\n\nAbre Unity Hub > Instalaciones > (tu Unity 6000.3) > Añadir módulos > marca \"Web Build Support\" e instálalo. Luego vuelve a usar este menú.",
                "Vale");
            return;
        }

        // ---- Ajustes que funcionan en itch.io ----
        PlayerSettings.WebGL.compressionFormat = compression;
        PlayerSettings.WebGL.decompressionFallback = false;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.WebGL.nameFilesAsHashes = false;
        PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;   // el juego usa try/catch al guardar
        PlayerSettings.stripEngineCode = true;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Medium);
        PlayerSettings.defaultWebScreenWidth = 960;
        PlayerSettings.defaultWebScreenHeight = 540;
        PlayerSettings.runInBackground = false;

        string[] scenes = System.Array.ConvertAll(EditorBuildSettings.scenes, s => s.path);
        if (scenes.Length == 0) scenes = new[] { "Assets/Scenes/SampleScene.unity" };

        if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutDir,
            target = BuildTarget.WebGL,
            targetGroup = BuildTargetGroup.WebGL,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Versión web", "La compilación ha fallado. Mira la Consola (los mensajes en rojo).", "Vale");
            return;
        }

        // ---- ZIP para itch.io (index.html en la raíz) ----
        if (File.Exists(ZipPath)) File.Delete(ZipPath);
        ZipFile.CreateFromDirectory(OutDir, ZipPath, System.IO.Compression.CompressionLevel.Optimal, false);
        long mb = new FileInfo(ZipPath).Length / (1024 * 1024);
        Debug.Log($"Entre Dos Mons: versión web lista en {Path.GetFullPath(ZipPath)} ({mb} MB).");
        EditorUtility.RevealInFinder(ZipPath);
        EditorUtility.DisplayDialog("Versión web",
            $"¡Lista! Se ha creado {ZipPath} ({mb} MB).\n\nSúbelo a itch.io como \"HTML\" y marca \"This file will be played in the browser\". Tamaño de la ventana: 960 × 540.",
            "Vale");
    }
}
