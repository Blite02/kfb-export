using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace KfbExport {
internal static class FolderPicker {
    [ComImport,Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7")]
    class Dialog {}
    [ComImport,Guid("42f85136-db7e-439c-85f1-e4075d135fc8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileDialog {
        [PreserveSig] int Show(IntPtr parent);
        void SetFileTypes();void SetFileTypeIndex();void GetFileTypeIndex();void Advise();void Unadvise();
        void SetOptions(uint flags);void GetOptions(out uint flags);
        void SetDefaultFolder();void SetFolder();void GetFolder();void GetCurrentSelection();
        void SetFileName();void GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)]string value);
        void SetOkButtonLabel();void SetFileNameLabel();void GetResult(out IShellItem item);
    }
    [ComImport,Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem {
        void BindToHandler();void GetParent();
        void GetDisplayName(uint type,[MarshalAs(UnmanagedType.LPWStr)]out string value);
    }
    public static string Choose(Window win,string title) {
        IFileDialog picker=null;
        IShellItem item=null;
        try {
            picker=(IFileDialog)new Dialog();
            uint options;picker.GetOptions(out options);
            picker.SetOptions(options|0x20|0x40|0x800|0x2000000);
            picker.SetTitle(title);
            int result=picker.Show(new WindowInteropHelper(win).Handle);
            if(result==unchecked((int)0x800704C7)) return null;
            Marshal.ThrowExceptionForHR(result);
            picker.GetResult(out item);
            string path;item.GetDisplayName(0x80058000,out path);return path;
        } catch(Exception e) {MessageBox.Show(win,e.Message,title);return null;}
        finally {
            if(item!=null) Marshal.ReleaseComObject(item);
            if(picker!=null) Marshal.ReleaseComObject(picker);
        }
    }
}
}
