// AI use note: The comments in this file were generated with Claude (Anthropic). No code was changed.
using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using EscapeThe90s.MetaProgression;
using EscapeThe90s.Contracts;

// Edit Mode tests for SaveSystem (Save and Load). They use the real save path, so SetUp moves any
// existing save aside and TearDown puts it back.
public class SaveSystemTests
{
    private static readonly int TypeCount = Enum.GetValues(typeof(UpgradeType)).Length;

    private string path, tempPath, backupPath;
    private int errorCount;   // counts OnPersistenceError events raised during a test

    [SetUp]
    public void SetUp()
    {
        path = Path.Combine(Application.persistentDataPath, "metaprogression.json");
        tempPath = path + ".tmp";
        backupPath = path + ".test_backup";

        Directory.CreateDirectory(Application.persistentDataPath);

        // Preserve a real save, then start every test from a clean slate.
        if (File.Exists(path) && !File.Exists(backupPath)) File.Move(path, backupPath);
        DeleteAll();

        errorCount = 0;
        SaveSystem.OnPersistenceError += OnError;
    }

    [TearDown]
    public void TearDown()
    {
        SaveSystem.OnPersistenceError -= OnError;
        DeleteAll();
        if (File.Exists(backupPath)) File.Move(backupPath, path);
    }

    private void OnError(string message) => errorCount++;

    // Removes the save, the temp file, and a temp "directory" (used by the write-failure test).
    private void DeleteAll()
    {
        if (File.Exists(path)) File.Delete(path);
        if (File.Exists(tempPath)) File.Delete(tempPath);
        if (Directory.Exists(tempPath)) Directory.Delete(tempPath, true);
    }

    // SaveSystem logs with Debug.LogError; Unity tests fail on unexpected errors, so tests that
    // trigger one must declare it first.
    private static void ExpectLoggedError() =>
        LogAssert.Expect(LogType.Error, new Regex(@"\[SaveSystem\]"));

    // Valid data with distinct levels (1, 2, 3, ...) so mix-ups between slots would be caught.
    private static SaveData MakeData(int currency)
    {
        var levels = new int[TypeCount];
        for (int i = 0; i < levels.Length; i++) levels[i] = i + 1;
        return new SaveData { currency = currency, upgradeLevels = levels };
    }

    // Reads the file directly, bypassing SaveSystem.Load.
    private SaveData ReadFile() => JsonUtility.FromJson<SaveData>(File.ReadAllText(path));

    // Builds a comma-separated list of "count" levels set to 1, for hand-written JSON.
    private static string LevelsJson(int count)
    {
        var parts = new string[count];
        for (int i = 0; i < count; i++) parts[i] = "1";
        return string.Join(",", parts);
    }

    // ---------------- Save ----------------

    // Happy path: file is written with the right content and no error is raised.
    [Test]
    public void Save_ValidData_WritesFileAndRaisesNoError()
    {
        SaveSystem.Save(MakeData(250));

        Assert.IsTrue(File.Exists(path));
        SaveData read = ReadFile();
        Assert.AreEqual(250, read.currency);
        CollectionAssert.AreEqual(MakeData(250).upgradeLevels, read.upgradeLevels);
        Assert.AreEqual(0, errorCount);
    }

    // Null data is reported as an error and no file is created.
    [Test]
    public void Save_NullData_RaisesErrorAndWritesNothing()
    {
        ExpectLoggedError();

        SaveSystem.Save(null);

        Assert.AreEqual(1, errorCount);
        Assert.IsFalse(File.Exists(path));
    }

    // A second save overwrites the first (covers the File.Replace branch).
    [Test]
    public void Save_ExistingFile_ReplacesContents()
    {
        SaveSystem.Save(MakeData(10));
        SaveSystem.Save(MakeData(99));

        Assert.AreEqual(99, ReadFile().currency);
        Assert.AreEqual(0, errorCount);
    }

    // The temp file must be gone after both a first save and a replacing save.
    [Test]
    public void Save_Success_LeavesNoTempFile()
    {
        SaveSystem.Save(MakeData(5));
        SaveSystem.Save(MakeData(6));

        Assert.IsFalse(File.Exists(tempPath));
    }

    // Failed write: the original save stays intact and an error is raised.
    [Test]
    public void Save_WriteFailure_KeepsOriginalAndRaisesError()
    {
        SaveSystem.Save(MakeData(10));

        // A directory at the temp path makes the temp write fail on every platform.
        Directory.CreateDirectory(tempPath);
        ExpectLoggedError();

        SaveSystem.Save(MakeData(999));

        Assert.AreEqual(1, errorCount);
        Assert.AreEqual(10, ReadFile().currency);
    }

    // Stress test: 100 saves in a row, each time the file is valid and no temp file remains.
    [Test]
    public void Save_RepeatedCalls_AlwaysValidJsonAndNoTempFile()
    {
        for (int i = 0; i < 100; i++)
        {
            SaveSystem.Save(MakeData(i));

            Assert.AreEqual(i, ReadFile().currency);
            Assert.IsFalse(File.Exists(tempPath));
        }
        Assert.AreEqual(0, errorCount);
    }

    // ---------------- Load ----------------

    // First launch: no file means defaults and no error.
    [Test]
    public void Load_MissingFile_ReturnsDefaultsWithoutError()
    {
        SaveData data = SaveSystem.Load();

        Assert.AreEqual(0, data.currency);
        CollectionAssert.AreEqual(new int[TypeCount], data.upgradeLevels);
        Assert.AreEqual(0, errorCount);
    }

    // Save then Load returns the same currency and levels.
    [Test]
    public void Load_AfterSave_RoundTripsCurrencyAndLevels()
    {
        SaveData saved = MakeData(250);
        SaveSystem.Save(saved);

        SaveData loaded = SaveSystem.Load();

        Assert.AreEqual(saved.currency, loaded.currency);
        CollectionAssert.AreEqual(saved.upgradeLevels, loaded.upgradeLevels);
        Assert.AreEqual(0, errorCount);
    }

    // The tests below feed Load a bad file. Each expects default progress plus exactly one error.

    // Not JSON at all.
    [Test]
    public void Load_MalformedJson_ReturnsDefaultsAndRaisesError()
    {
        File.WriteAllText(path, "not json");
        ExpectLoggedError();

        SaveData data = SaveSystem.Load();

        Assert.AreEqual(0, data.currency);
        CollectionAssert.AreEqual(new int[TypeCount], data.upgradeLevels);
        Assert.AreEqual(1, errorCount);
    }

    // Valid JSON but no levels array (fails the null check).
    [Test]
    public void Load_MissingFields_ReturnsDefaultsAndRaisesError()
    {
        File.WriteAllText(path, "{}");
        ExpectLoggedError();

        SaveData data = SaveSystem.Load();

        Assert.AreEqual(0, data.currency);
        CollectionAssert.AreEqual(new int[TypeCount], data.upgradeLevels);
        Assert.AreEqual(1, errorCount);
    }

    // Negative currency is rejected.
    [Test]
    public void Load_NegativeCurrency_ReturnsDefaultsAndRaisesError()
    {
        File.WriteAllText(path,
            $"{{\"currency\":-5,\"upgradeLevels\":[{LevelsJson(TypeCount)}]}}");
        ExpectLoggedError();

        SaveData data = SaveSystem.Load();

        Assert.AreEqual(0, data.currency);
        CollectionAssert.AreEqual(new int[TypeCount], data.upgradeLevels);
        Assert.AreEqual(1, errorCount);
    }

    // A single negative level rejects the whole file.
    [Test]
    public void Load_NegativeLevel_ReturnsDefaultsAndRaisesError()
    {
        var levels = new string[TypeCount];
        for (int i = 0; i < levels.Length; i++) levels[i] = "1";
        levels[0] = "-1";
        File.WriteAllText(path,
            $"{{\"currency\":50,\"upgradeLevels\":[{string.Join(",", levels)}]}}");
        ExpectLoggedError();

        SaveData data = SaveSystem.Load();

        Assert.AreEqual(0, data.currency);
        CollectionAssert.AreEqual(new int[TypeCount], data.upgradeLevels);
        Assert.AreEqual(1, errorCount);
    }

    // Level array longer than the enum is rejected (a shorter one would be too).
    [Test]
    public void Load_WrongLevelCount_ReturnsDefaultsAndRaisesError()
    {
        File.WriteAllText(path,
            $"{{\"currency\":50,\"upgradeLevels\":[{LevelsJson(TypeCount + 1)}]}}");
        ExpectLoggedError();

        SaveData data = SaveSystem.Load();

        Assert.AreEqual(0, data.currency);
        CollectionAssert.AreEqual(new int[TypeCount], data.upgradeLevels);
        Assert.AreEqual(1, errorCount);
    }

    // Load never deletes or overwrites an invalid file, so it can be inspected or recovered.
    [Test]
    public void Load_InvalidFile_IsLeftOnDisk()
    {
        File.WriteAllText(path, "not json");
        ExpectLoggedError();

        SaveSystem.Load();

        Assert.AreEqual("not json", File.ReadAllText(path));
    }
}