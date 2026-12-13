$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$hlslPath = Join-Path $repoRoot "src\Optiwin.App\Shaders\LiquidGlass.hlsl"
$psPath = Join-Path $repoRoot "src\Optiwin.App\Shaders\LiquidGlass.ps"

if (-not (Test-Path $hlslPath)) {
    throw "HLSL source not found at $hlslPath"
}

$sourceDef = @"
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

public static class HlslCompiler
{
    [DllImport("d3dcompiler_47.dll", CallingConvention = CallingConvention.StdCall, CharSet = CharSet.Ansi)]
    private static extern int D3DCompile(
        [MarshalAs(UnmanagedType.LPArray)] byte[] pSrcData,
        IntPtr SrcDataSize,
        string pSourceName,
        IntPtr pDefines,
        IntPtr pInclude,
        string pEntrypoint,
        string pTarget,
        uint Flags1,
        uint Flags2,
        out IntPtr ppCode,
        out IntPtr ppErrorMsgs);

    [ComImport, Guid("8BA5FB08-5195-40e2-AC58-0D989C3A0102"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ID3DBlob
    {
        [PreserveSig] IntPtr GetBufferPointer();
        [PreserveSig] IntPtr GetBufferSize();
    }

    public static void CompilePs30(string hlslPath, string outputPath)
    {
        var bytes = File.ReadAllBytes(hlslPath);
        IntPtr codePtr;
        IntPtr errPtr;
        int hr = D3DCompile(
            bytes,
            (IntPtr)bytes.Length,
            Path.GetFileName(hlslPath),
            IntPtr.Zero,
            IntPtr.Zero,
            "main",
            "ps_3_0",
            0,
            0,
            out codePtr,
            out errPtr);

        string errMsg = string.Empty;
        if (errPtr != IntPtr.Zero)
        {
            var errBlob = (ID3DBlob)Marshal.GetObjectForIUnknown(errPtr);
            int errSize = errBlob.GetBufferSize().ToInt32();
            if (errSize > 0)
            {
                var errBytes = new byte[errSize];
                Marshal.Copy(errBlob.GetBufferPointer(), errBytes, 0, errSize);
                errMsg = Encoding.ASCII.GetString(errBytes).TrimEnd('\0');
            }
            Marshal.Release(errPtr);
        }

        if (hr != 0 || codePtr == IntPtr.Zero)
        {
            throw new InvalidOperationException("D3DCompile failed (HRESULT 0x" + hr.ToString("X8") + "): " + errMsg);
        }

        try
        {
            var codeBlob = (ID3DBlob)Marshal.GetObjectForIUnknown(codePtr);
            int size = codeBlob.GetBufferSize().ToInt32();
            var compiled = new byte[size];
            Marshal.Copy(codeBlob.GetBufferPointer(), compiled, 0, size);
            File.WriteAllBytes(outputPath, compiled);
            Console.WriteLine("Compiled " + Path.GetFileName(hlslPath) + " -> " + outputPath + " (" + size + " bytes)");
        }
        finally
        {
            Marshal.Release(codePtr);
        }
    }
}
"@

Add-Type -TypeDefinition $sourceDef
[HlslCompiler]::CompilePs30($hlslPath, $psPath)
