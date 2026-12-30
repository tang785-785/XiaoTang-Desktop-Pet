using System;
using Microsoft.Win32;
using System.Windows.Forms;

namespace JuanJuan
{
    // Only the current user's named startup entry. Opening Settings is read-only.
    internal sealed class Startup
    {
        const string RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
        const string ValueName="XiaoTangDesktopPet";
        readonly bool testing;
        string simulated;
        public Startup(bool testMode){ testing=testMode; }
        internal static string Command(string path){return "\""+path+"\"";}
        internal static bool Matches(string entry,string path)
        {
            return String.Equals(entry,Command(path),StringComparison.OrdinalIgnoreCase);
        }
        string ReadValue()
        {
            if(testing)return simulated;
            using(RegistryKey key=Registry.CurrentUser.OpenSubKey(RunKey,false)){
                if(key==null)return null;
                object raw=key.GetValue(ValueName,null,RegistryValueOptions.DoNotExpandEnvironmentNames);
                if(raw!=null && !(raw is string))throw new InvalidOperationException("已有同名启动项，请检查 Windows 启动设置。");
                return raw as string;
            }
        }
        public bool Read(out bool different)
        {
            string entry=ReadValue();
            bool on=Matches(entry,Application.ExecutablePath);
            different=!on && !String.IsNullOrEmpty(entry);
            return on;
        }
        public void Set(bool on)
        {
            string target=Command(Application.ExecutablePath);
            if(testing)simulated=on?target:null;
            else{
                using(RegistryKey key=Registry.CurrentUser.CreateSubKey(RunKey)){
                    if(key==null)throw new UnauthorizedAccessException("无法修改当前账户的启动项。");
                    if(on) {
                        if(target.Length>260)throw new InvalidOperationException("程序路径过长，请将小唐放在路径较短的文件夹内。");
                        key.SetValue(ValueName,target,RegistryValueKind.String);
                    } else if(Matches(key.GetValue(ValueName) as string,Application.ExecutablePath))
                        key.DeleteValue(ValueName,false);
                }
            }
            bool different;
            if(Read(out different)!=on || different)throw new InvalidOperationException("请检查 Windows 的启动应用设置。");
        }
    }
}
