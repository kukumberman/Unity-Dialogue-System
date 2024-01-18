using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Yarn.Compiler;
using Yarn.Unity;
using Google.Protobuf;
using UnityEngine;

public sealed class YarnRuntimeParser
{
    private CompilationResult _compilationResult;

    public readonly List<CompilationJob.File> _files = new();

    public YarnRuntimeParser AddSourceFile(string source, string fileName = null)
    {
        _files.Add(
            new CompilationJob.File
            {
                Source = source,
                FileName = !string.IsNullOrEmpty(fileName)
                    ? fileName
                    : string.Format("{0}.yarn", _files.Count)
            }
        );
        return this;
    }

    public YarnProject CreateProject()
    {
        var compilationJob = new CompilationJob { Files = _files, };

        _compilationResult = Compiler.Compile(compilationJob);

        var errors = _compilationResult.Diagnostics.Where(
            d => d.Severity == Diagnostic.DiagnosticSeverity.Error
        );
        if (errors.Count() > 0)
        {
            var errorGroups = errors.GroupBy(e => e.FileName);
            foreach (var errorGroup in errorGroups)
            {
                var errorMessages = errorGroup.Select(e => e.ToString()).ToList();

                foreach (var error in errorGroup)
                {
                    var relativeErrorFileName = error.FileName;
                    Debug.LogError(
                        $"Error compiling <a href=\"{relativeErrorFileName}\">{relativeErrorFileName}</a> line {error.Range.Start.Line + 1}: {error.Message}"
                    );
                }
            }
        }

        if (_compilationResult.Program == null)
        {
            throw new Exception("Failed to compile program");
        }

        var projectAsset = ScriptableObject.CreateInstance<YarnProject>();
        projectAsset.baseLocalization = null;
        projectAsset.compiledYarnProgram = null;
        projectAsset.lineMetadata = null;
        projectAsset.localizations = new List<Localization>();
        projectAsset.localizationType = LocalizationType.YarnInternal;
        projectAsset.searchAssembliesForActions = new List<string>();

        projectAsset.compiledYarnProgram = CombileYarnProgram();

        projectAsset.baseLocalization = CreateLocalization();
        projectAsset.localizations.Add(projectAsset.baseLocalization);

        projectAsset.lineMetadata = CreateLineMetadata();

        return projectAsset;
    }

    private byte[] CombileYarnProgram()
    {
        byte[] compiledBytes = null;

        using (var memoryStream = new MemoryStream())
        using (var outputStream = new CodedOutputStream(memoryStream))
        {
            _compilationResult.Program.WriteTo(outputStream);
            outputStream.Flush();

            compiledBytes = memoryStream.ToArray();
        }

        return compiledBytes;
    }

    private Localization CreateLocalization()
    {
        // unable to call internal method on existing Localization instance
        // newLocalization.AddLocalisedStringToAsset(entry.ID, entry.Text);

        var unused = "default";
        var localization = ScriptableObject.CreateInstance<Localization>();
        localization.LocaleCode = unused;
        localization.name = unused;

        IEnumerable<StringTableEntry> stringTable = GenerateStringsTable();
        var methodInfo = typeof(Localization).GetMethod(
            "AddLocalisedStringToAsset",
            BindingFlags.Instance | BindingFlags.NonPublic
        );
        var args = new object[2];

        foreach (var entry in stringTable)
        {
            args[0] = entry.ID;
            args[1] = entry.Text;
            methodInfo.Invoke(localization, args);
        }

        return localization;
    }

    private LineMetadata CreateLineMetadata()
    {
        // unable to call internal ctor of LineMetadata with collection of internal LineMetadataTableEntry
        // projectAsset.lineMetadata = new LineMetadata(LineMetadataTableEntriesFromCompilationResult(compilationResult));

        var type = Type.GetType("Yarn.Unity.LineMetadataTableEntry, YarnSpinner.Unity");

        var t1 = typeof(List<>);
        var t2 = t1.MakeGenericType(type);
        var list = Activator.CreateInstance(t2) as IList;

        var lineMetadataTableEntries = LineMetadataTableEntriesFromCompilationResult(
            _compilationResult
        );

        var structFlags = BindingFlags.Instance | BindingFlags.Public;
        var f1 = type.GetField("ID", structFlags);
        var f2 = type.GetField("File", structFlags);
        var f3 = type.GetField("Node", structFlags);
        var f4 = type.GetField("LineNumber", structFlags);
        var f5 = type.GetField("Metadata", structFlags);

        var structInstance = Activator.CreateInstance(type);

        foreach (var entry in lineMetadataTableEntries)
        {
            if (entry.Metadata.Length == 0)
            {
                continue;
            }

            f1.SetValue(structInstance, entry.ID);
            f2.SetValue(structInstance, entry.File);
            f3.SetValue(structInstance, entry.Node);
            f4.SetValue(structInstance, entry.LineNumber);
            f5.SetValue(structInstance, entry.Metadata);
            list.Add(structInstance);
        }

        var ctor = typeof(LineMetadata).GetTypeInfo().DeclaredConstructors.First();
        var lineMetadata = ctor.Invoke(new object[] { list }) as LineMetadata;

        return lineMetadata;
    }

    /// <summary>
    /// Pasted from YarnProjectImporter
    /// </summary>
    /// <returns></returns>
    private IEnumerable<StringTableEntry> GenerateStringsTable()
    {
        CompilationResult? compilationResult = _compilationResult;

        if (!compilationResult.HasValue)
        {
            // We only get no value if we have no scripts to work with.
            // In this case, return an empty collection - there's no
            // error, but there's no content either.
            return new List<StringTableEntry>();
        }

        var errors = compilationResult.Value.Diagnostics.Where(
            d => d.Severity == Diagnostic.DiagnosticSeverity.Error
        );

        if (errors.Count() > 0)
        {
            Debug.LogError(
                $"Can't generate a strings table from a Yarn Project that contains compile errors",
                null
            );
            return null;
        }

        return compilationResult.Value.StringTable.Select(
            x =>
                new StringTableEntry
                {
                    ID = x.Key,
                    //Language = GetProject().BaseLanguage,
                    Text = x.Value.text,
                    File = x.Value.fileName,
                    Node = x.Value.nodeName,
                    LineNumber = x.Value.lineNumber.ToString(),
                    //Lock = YarnImporter.GetHashString(x.Value.text, 8),
                    //Comment = GenerateCommentWithLineMetadata(x.Value.metadata),
                }
        );
    }

    /// <summary>
    /// Pasted from YarnProjectImporter
    /// </summary>
    /// <param name="result"></param>
    /// <returns></returns>
    private IEnumerable<MyLineMetadataTableEntry> LineMetadataTableEntriesFromCompilationResult(
        CompilationResult result
    )
    {
        return result.StringTable
            .Select(
                x =>
                    new MyLineMetadataTableEntry
                    {
                        ID = x.Key,
                        File = x.Value.fileName,
                        Node = x.Value.nodeName,
                        LineNumber = x.Value.lineNumber.ToString(),
                        Metadata = x.Value.metadata.Where(x => !x.StartsWith("line:")).ToArray(),
                    }
            )
            .Where(x => x.Metadata.Length > 0);
    }

    private struct MyLineMetadataTableEntry
    {
        public string ID;
        public string File;
        public string Node;
        public string LineNumber;
        public string[] Metadata;
    }
}
