#!/usr/bin/env python3
"""
Developer helpers that work WITHOUT the Unity Editor (handy while the Editor is open,
because batchmode can't run on a project that is already open).

  python Tools/dev.py compile   Compile game + editor script + tests against Unity's DLLs.
  python Tools/dev.py test      Run the pure-C# rule tests (Core/*) in a .NET console harness.

Needs: the .NET SDK (dotnet on PATH) and BlockBuddies.csproj in the project root.
Unity generates that csproj (it is git-ignored); if it is missing, open the project in Unity
and use Assets > Open C# Project once.

How it works: it copies the reference list from Unity's generated BlockBuddies.csproj, swaps the
file list for globs over Assets/Scripts, Assets/Editor and Assets/Tests, and builds in a temp dir.
"""
import glob
import os
import re
import subprocess
import sys
import tempfile

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
WORK = os.path.join(tempfile.gettempdir(), "blockbuddies-devcheck")


def p(*parts):
    return os.path.join(ROOT, *parts).replace("\\", "/")


def unity_managed_dir():
    with open(p("ProjectSettings", "ProjectVersion.txt"), encoding="utf-8") as f:
        version = re.search(r"m_EditorVersion:\s*(\S+)", f.read()).group(1)
    return f"C:/Program Files/Unity/Hub/Editor/{version}/Editor/Data/Managed/UnityEngine"


def nunit_dll():
    hits = glob.glob(p("Library", "PackageCache", "com.unity.ext.nunit*", "net472", "unity-custom", "nunit.framework.dll"))
    if not hits:
        sys.exit("nunit.framework.dll not found in Library/PackageCache (open the project in Unity once).")
    return hits[0].replace("\\", "/")


def run(cmd, cwd):
    proc = subprocess.run(cmd, cwd=cwd, capture_output=True, text=True)
    return proc.returncode, proc.stdout + proc.stderr


def compile_check():
    src = p("BlockBuddies.csproj")
    if not os.path.exists(src):
        sys.exit("BlockBuddies.csproj missing: open the project in Unity (Assets > Open C# Project) first.")
    s = open(src, encoding="utf-8-sig").read()
    s = re.sub(r'\s*<Compile Include="[^"]*" />', "", s)
    s = re.sub(r'\s*<Analyzer Include="[^"]*" />', "", s)
    s = s.replace("<HintPath>Library", f"<HintPath>{p('Library')}")
    s = s.replace("Temp\\obj", "obj").replace("Temp\\bin", "bin")
    items = "\n".join([
        f'    <Compile Include="{p("Assets", "Scripts")}/**/*.cs" />',
        f'    <Compile Include="{p("Assets", "Editor")}/**/*.cs" />',
        f'    <Compile Include="{p("Assets", "Tests")}/**/*.cs" />',
        f'    <Reference Include="nunit.framework"><HintPath>{nunit_dll()}</HintPath></Reference>',
    ])
    s = s.replace('<ProjectCapability Include="Unity" />', items + '\n    <ProjectCapability Include="Unity" />', 1)

    work = os.path.join(WORK, "compile")
    os.makedirs(work, exist_ok=True)
    with open(os.path.join(work, "All.csproj"), "w", encoding="utf-8") as f:
        f.write(s)
    code, out = run(["dotnet", "build", "All.csproj", "-nologo", "-v", "q"], work)
    lines = sorted({re.sub(r"\s*\[[^\]]*\.csproj\]$", "", l.strip())
                    for l in out.splitlines()
                    if ("error" in l or "warning CS" in l) and "MSB3245" not in l})
    for l in lines:
        print(l)
    print("COMPILE OK" if code == 0 else "COMPILE FAILED")
    return code


RUNNER = r'''
using System; using System.Linq; using System.Reflection; using NUnit.Framework;
int pass = 0, fail = 0;
var types = typeof(Program).Assembly.GetTypes()
    .Where(t => t.Namespace == "BlockBuddies.Tests" && !t.Name.StartsWith("HighScore")); // those need Unity's JsonUtility
foreach (var t in types)
foreach (var m in t.GetMethods().Where(m => m.GetCustomAttribute<TestAttribute>() != null))
{
    var o = Activator.CreateInstance(t);
    void Call(Type attr) { foreach (var x in t.GetMethods().Where(x => x.GetCustomAttribute(attr) != null)) x.Invoke(o, null); }
    try { Call(typeof(SetUpAttribute)); m.Invoke(o, null); pass++; Console.WriteLine($"PASS {t.Name}.{m.Name}"); }
    catch (TargetInvocationException e)
    {
        var ie = e.InnerException;
        if (ie is InconclusiveException) { Console.WriteLine($"SKIP {t.Name}.{m.Name}: {ie.Message}"); continue; }
        fail++; Console.WriteLine($"FAIL {t.Name}.{m.Name}: {ie.GetType().Name}: {ie.Message}");
    }
    finally { try { Call(typeof(TearDownAttribute)); } catch { } }
}
Console.WriteLine($"{pass} passed, {fail} failed");
return fail == 0 ? 0 : 1;
partial class Program {}
'''


def core_tests():
    managed = unity_managed_dir()
    csproj = f'''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework>
    <Nullable>disable</Nullable><EnableDefaultCompileItems>false</EnableDefaultCompileItems><NoWarn>CS8632</NoWarn></PropertyGroup>
  <ItemGroup>
    <Compile Include="Program.cs" />
    <Compile Include="{p("Assets", "Scripts", "Core")}/*.cs" />
    <Compile Include="{p("Assets", "Scripts", "Data", "HighScoreStore.cs")}" />
    <Compile Include="{p("Assets", "Tests", "EditMode")}/*.cs" />
    <Reference Include="nunit.framework"><HintPath>{nunit_dll()}</HintPath></Reference>
    <Reference Include="UnityEngine.CoreModule"><HintPath>{managed}/UnityEngine.CoreModule.dll</HintPath></Reference>
    <Reference Include="UnityEngine.JSONSerializeModule"><HintPath>{managed}/UnityEngine.JSONSerializeModule.dll</HintPath></Reference>
  </ItemGroup>
</Project>'''
    work = os.path.join(WORK, "tests")
    os.makedirs(work, exist_ok=True)
    with open(os.path.join(work, "Runner.csproj"), "w", encoding="utf-8") as f:
        f.write(csproj)
    with open(os.path.join(work, "Program.cs"), "w", encoding="utf-8") as f:
        f.write(RUNNER)
    code, out = run(["dotnet", "run", "--nologo"], work)
    for l in out.splitlines():
        if l.startswith(("PASS", "FAIL", "SKIP")) or "passed," in l or "error" in l:
            print(l)
    return code


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else ""
    if cmd == "compile":
        sys.exit(compile_check())
    if cmd == "test":
        sys.exit(core_tests())
    print(__doc__)
    sys.exit(2)
