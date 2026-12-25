using System;
using System.IO;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class AndroidBuildScript
{
    [MenuItem("COSMO VR/Compilar APK Android (COSMO VR)")]
    public static void BuildAndroidAPK()
    {
        string buildDir = Path.Combine(Directory.GetCurrentDirectory(), "Builds", "Android");
        if (!Directory.Exists(buildDir))
        {
            Directory.CreateDirectory(buildDir);
        }

        string apkPath = Path.Combine(buildDir, "COSMO_VR.apk");
        Debug.Log("[AndroidBuildScript] Iniciando compilação do APK Android COSMO VR...");
        Debug.Log($"[AndroidBuildScript] Destino do APK: {apkPath}");

        // 1. Configura ferramentas Android embutidas no Unity 6000.6.9f1
        string unityRoot = @"C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Data\PlaybackEngines\AndroidPlayer";
        if (Directory.Exists(unityRoot))
        {
            EditorPrefs.SetString("AndroidSdkRoot", Path.Combine(unityRoot, "SDK"));
            EditorPrefs.SetString("AndroidNdkRootR23b", Path.Combine(unityRoot, "NDK"));
            EditorPrefs.SetString("AndroidNdkRoot", Path.Combine(unityRoot, "NDK"));
            EditorPrefs.SetString("JdkPath", Path.Combine(unityRoot, "OpenJDK"));
            EditorPrefs.SetBool("SdkUseEmbedded", true);
            EditorPrefs.SetBool("NdkUseEmbedded", true);
            EditorPrefs.SetBool("JdkUseEmbedded", true);
        }

        // 2. Alterna o Build Target para Android se necessário
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        }

        // 3. Sincroniza a cena principal
        try
        {
            LabVR_AutoSetup.ExecuteSetup();
            Debug.Log("[AndroidBuildScript] Cena ArenaPrincipal sincronizada e salva com sucesso.");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AndroidBuildScript] Aviso durante montagem da cena: {ex.Message}");
        }

        // 4. Identidade Oficial do Aplicativo Android: COSMO VR + Ícone Personalizado!
        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;

        PlayerSettings.companyName = "COSMO VR";
        PlayerSettings.productName = "COSMO VR";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.cosmovr.astrofisica");

        ConfigureCustomAppIcon();

        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        try { PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, true); }
        catch (Exception ex) { Debug.LogWarning($"[AndroidBuildScript] Graphics APIs: {ex.Message}"); }

        string[] scenes = new string[] { "Assets/Scenes/ArenaPrincipal.unity" };

        BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = apkPath,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        Debug.Log("[AndroidBuildScript] Executando BuildPipeline.BuildPlayer...");
        BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
        BuildSummary summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            // Mantém também uma cópia com o nome antigo para conveniência
            string legacyCopy = Path.Combine(buildDir, "LaboratorioVR_CosmosSandbox.apk");
            try { File.Copy(apkPath, legacyCopy, true); }
            catch (Exception ex) { Debug.LogWarning($"[AndroidBuildScript] Aviso cópia: {ex.Message}"); }

            float sizeMb = summary.totalSize / (1024f * 1024f);
            Debug.Log("==========================================================================");
            Debug.Log("[AndroidBuildScript] SUCESSO ABSOLUTO! APK COSMO VR GERADO COM SUCESSO!");
            Debug.Log($"[AndroidBuildScript] Arquivo Principal: {apkPath}");
            Debug.Log($"[AndroidBuildScript] Nome do App Instalado: {PlayerSettings.productName}");
            Debug.Log($"[AndroidBuildScript] Tamanho Total: {sizeMb:F2} MB");
            Debug.Log($"[AndroidBuildScript] Tempo de Compilação: {summary.totalTime.TotalSeconds:F1} segundos");
            Debug.Log("==========================================================================");
        }
        else
        {
            Debug.LogError($"[AndroidBuildScript] FALHA NA COMPILAÇÃO DO APK! Erros: {summary.totalErrors}");
            foreach (var step in report.steps)
                foreach (var msg in step.messages)
                    if (msg.type == LogType.Error || msg.type == LogType.Exception)
                        Debug.LogError($"[Passo: {step.name}] {msg.content}");
            throw new Exception($"Falha ao compilar APK: {summary.totalErrors} erros encontrados.");
        }
    }

    private static void ConfigureCustomAppIcon()
    {
        const string iconAssetPath = "Assets/Resources/CosmoVR_AppIcon.png";
        AssetDatabase.ImportAsset(iconAssetPath, ImportAssetOptions.ForceUpdate);

        TextureImporter importer = AssetImporter.GetAtPath(iconAssetPath) as TextureImporter;
        if (importer != null)
        {
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.isReadable = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 1024;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(iconAssetPath);
        if (iconTex == null)
        {
            Debug.LogWarning($"[AndroidBuildScript] Ícone não encontrado em {iconAssetPath}!");
            return;
        }

        // Ícone padrão global (herdado por fallbacks) + Ícone Adaptativo Android 8+ (API 26+)
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new Texture2D[] { iconTex }, IconKind.Any);

        try
        {
            var adaptiveIcons = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            for (int i = 0; i < adaptiveIcons.Length; i++) adaptiveIcons[i].SetTextures(iconTex, iconTex);
            PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive, adaptiveIcons);

            Debug.Log("[AndroidBuildScript] Ícone personalizado COSMO VR aplicado (Default + Android Adaptive)!");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[AndroidBuildScript] Aviso ao configurar ícones Android: {ex.Message}");
        }
    }
}
