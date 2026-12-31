using System;
using System.IO;
using System.Linq;

// Stable data has a permanent home. Do not move referenced CAD files or reuse preview receipts.
static class UserLibrary {
#if UPDATE_TRIAL
 internal static string Root=>Path.Combine(UpgradeTrial.Home,"Library");
#else
 internal static string Root=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Zouma","Library");
#endif
 internal static string Prior(string root){
  if(!string.Equals(Path.GetFileName(root),"Library",StringComparison.OrdinalIgnoreCase))return root;
  return Path.Combine(Path.GetDirectoryName(root),"Library011");
 }
 internal static string Prepare(string root){
  var old=Prior(root);
  if(old==root||Directory.Exists(root)||!Directory.Exists(old))return root;
  string staging=root+"."+Guid.NewGuid().ToString("N")+".tmp";
  Directory.CreateDirectory(staging);
  try{
   foreach(var src in Directory.EnumerateFiles(old)){
    string name=Path.GetFileName(src);
    if(name.StartsWith("macro",StringComparison.OrdinalIgnoreCase))continue;
    if(!new[]{".txt",".json",".bak",".CATPart",".SLDPRT"}.Contains(Path.GetExtension(name),StringComparer.OrdinalIgnoreCase))continue;
    if((File.GetAttributes(src)&FileAttributes.ReparsePoint)!=0)throw new IOException(src);
    File.Copy(src,Path.Combine(staging,name));
   }
   // Publish the entire snapshot together, never overwrite an existing profile.
   try{Directory.Move(staging,root);}catch(IOException)when(Directory.Exists(root)){}
   return root;
  }finally{
   if(Directory.Exists(staging)){
    foreach(string f in Directory.EnumerateFiles(staging))File.Delete(f);
    Directory.Delete(staging);
   }
  }
 }
}
