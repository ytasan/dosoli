using System;
using System.Runtime.InteropServices;

namespace Dosoli
{
    internal static class ExplorerFiles
    {
        private static readonly Guid ShellWindowsClass = new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39");
        private static readonly Guid TopLevelBrowser = new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
        private const uint Selection = 1;
        private const uint FileSystem = 0x40000000, Folder = 0x20000000;
        private const uint AllowUndo = 0x0040, AddUndoRecord = 0x20000000;

        internal static string Transfer(IntPtr explorer, string destination, bool move)
        {
            IShellItemArray selection = null;
            IShellItem folder = null;
            IFileOperation operation = null;
            try
            {
                if (Native.GetForegroundWindow() != explorer) return null;
                selection = ReadSelection(explorer);
                if (selection == null) return "Select a file or folder in File Explorer first.";

                uint attributes;
                selection.GetAttributes(1, FileSystem, out attributes); // All selected items must be file-system objects.
                if ((attributes & FileSystem) == 0) return "The selection includes an item outside the file system.";

                string path = Settings.ExpandPath(destination).Replace('/', '\\');
                if (!Settings.IsAbsoluteFolderPath(path)) return "The destination folder path is invalid.";
                Guid itemInterface = typeof(IShellItem).GUID;
                if (SHCreateItemFromParsingName(path, IntPtr.Zero, ref itemInterface, out folder) < 0 || folder == null)
                    return "Could not find or open the destination folder.\n" + path;
                folder.GetAttributes(FileSystem | Folder, out attributes);
                if ((attributes & (FileSystem | Folder)) != (FileSystem | Folder))
                    return "The destination must be a file system folder.\n" + path;

                operation = (IFileOperation)new FileOperation();
                operation.SetOperationFlags(AllowUndo | AddUndoRecord);
                operation.SetOwnerWindow(explorer);
                if (move) operation.MoveItems(selection, folder);
                else operation.CopyItems(selection, folder);

                int result = operation.PerformOperations();
                bool aborted;
                operation.GetAnyOperationsAborted(out aborted);
                if (result == unchecked((int)0x800704C7) || aborted)
                    return "The file operation was interrupted. Check the destination folder.";
                Marshal.ThrowExceptionForHR(result);
                return null;
            }
            catch (COMException error)
            {
                return "Could not complete the file operation. Windows error code " + error.ErrorCode.ToString("X8") + ".";
            }
            finally
            {
                Release(operation);
                Release(folder);
                Release(selection);
            }
        }

        private static IShellItemArray ReadSelection(IntPtr explorer)
        {
            IntPtr activeTab = Native.VisibleExplorerTab(explorer);
            object collection = Activator.CreateInstance(Type.GetTypeFromCLSID(ShellWindowsClass));
            try
            {
                int count = ((dynamic)collection).Count;
                for (int i = 0; i < count; i++)
                {
                    object entry = null;
                    IShellBrowser browser = null;
                    IShellView view = null;
                    try
                    {
                        entry = ((dynamic)collection).Item(i);
                        if (entry == null || (long)((dynamic)entry).HWND != explorer.ToInt64()) continue;
                        var service = entry as IShellServiceProvider;
                        if (service == null) continue;
                        Guid serviceId = TopLevelBrowser;
                        Guid browserInterface = typeof(IShellBrowser).GUID;
                        if (service.QueryService(ref serviceId, ref browserInterface, out browser) < 0 || browser == null)
                            continue;

                        IntPtr browserWindow;
                        if (browser.GetWindow(out browserWindow) < 0 || !Native.IsWindowVisible(browserWindow)) continue;
                        if (activeTab != IntPtr.Zero && browserWindow != activeTab) continue;
                        if (browser.QueryActiveShellView(out view) < 0 || view == null) continue;
                        IntPtr viewWindow;
                        if (view.GetWindow(out viewWindow) < 0 || !Native.IsWindowVisible(viewWindow)
                            || !Native.IsChild(explorer, viewWindow)) continue;
                        if (Native.GetForegroundWindow() != explorer || Native.VisibleExplorerTab(explorer) != activeTab)
                            return null;

                        var folder = view as IFolderView;
                        if (folder == null) continue;
                        int selectedCount;
                        folder.ItemCount(Selection, out selectedCount);
                        if (selectedCount == 0) return null;
                        Guid arrayInterface = typeof(IShellItemArray).GUID;
                        IShellItemArray items;
                        folder.Items(Selection, ref arrayInterface, out items);
                        return items;
                    }
                    catch (COMException)
                    {
                        // Explorer can close a window or change views while ShellWindows is being enumerated.
                    }
                    finally
                    {
                        Release(view);
                        Release(browser);
                        Release(entry);
                    }
                }
                return null;
            }
            finally
            {
                Release(collection);
            }
        }

        private static void Release(object value)
        {
            if (value != null) Marshal.ReleaseComObject(value);
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
        private static extern int SHCreateItemFromParsingName([MarshalAs(UnmanagedType.LPWStr)] string path,
            IntPtr bindContext, ref Guid interfaceId, out IShellItem item);

        // The unused entries preserve the order of the native COM vtables.
        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("6D5140C1-7436-11CE-8034-00AA006009FA")]
        private interface IShellServiceProvider
        {
            [PreserveSig] int QueryService(ref Guid service, ref Guid interfaceId, out IShellBrowser browser);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214E2-0000-0000-C000-000000000046")]
        private interface IShellBrowser
        {
            [PreserveSig] int GetWindow(out IntPtr window);
            void ContextSensitiveHelp();
            void InsertMenusSB();
            void SetMenuSB();
            void RemoveMenusSB();
            void SetStatusTextSB();
            void EnableModelessSB();
            void TranslateAcceleratorSB();
            void BrowseObject();
            void GetViewStateStream();
            void GetControlWindow();
            void SendControlMsg();
            [PreserveSig] int QueryActiveShellView(out IShellView view);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214E3-0000-0000-C000-000000000046")]
        private interface IShellView
        {
            [PreserveSig] int GetWindow(out IntPtr window);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE")]
        private interface IFolderView
        {
            void GetCurrentViewMode();
            void SetCurrentViewMode();
            void GetFolder();
            void Item();
            void ItemCount(uint flags, out int count);
            void Items(uint flags, ref Guid interfaceId, out IShellItemArray items);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("B63EA76D-1F85-456F-A19C-48159EFA858B")]
        private interface IShellItemArray
        {
            void BindToHandler();
            void GetPropertyStore();
            void GetPropertyDescriptionList();
            void GetAttributes(uint attributeFlags, uint mask, out uint attributes);
        }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE")]
        private interface IShellItem
        {
            void BindToHandler();
            void GetParent();
            void GetDisplayName();
            void GetAttributes(uint mask, out uint attributes);
        }

        [ComImport, Guid("3AD05575-8857-4850-9277-11B85BDB8E09")]
        private class FileOperation { }

        [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8")]
        private interface IFileOperation
        {
            void Advise();
            void Unadvise();
            void SetOperationFlags(uint flags);
            void SetProgressMessage();
            void SetProgressDialog();
            void SetProperties();
            void SetOwnerWindow(IntPtr owner);
            void ApplyPropertiesToItem();
            void ApplyPropertiesToItems();
            void RenameItem();
            void RenameItems();
            void MoveItem();
            void MoveItems([MarshalAs(UnmanagedType.IUnknown)] object items, IShellItem destination);
            void CopyItem();
            void CopyItems([MarshalAs(UnmanagedType.IUnknown)] object items, IShellItem destination);
            void DeleteItem();
            void DeleteItems();
            void NewItem();
            [PreserveSig] int PerformOperations();
            void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
        }
    }
}
