using System;
using System.Dynamic;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Linq;
class SwObject:DynamicObject {
 public object raw;
 public SwObject(object value){raw=value;}
 public static object Unwrap(object o)=>o is SwObject a?a.raw:o;
 public static bool Same(object a,object b)=>ReferenceEquals(Unwrap(a),Unwrap(b));
 public static dynamic Wrap(object v){
   if(v==null)return null;
   if(Marshal.IsComObject(v))return new SwObject(v);
   if(v is object[] arr)return arr.Select(e=>(object)Wrap(e)).ToArray();
   return v;
 }
 public dynamic Run(string name,BindingFlags mode,params object[] args){
   object[] a=args.Select(Unwrap).ToArray();
   ParameterModifier[] mods=null;
   if(args.Any(v=>v is OutInt)){
    var mod=new ParameterModifier(args.Length);
    for(int i=0;i<args.Length;i++)if(args[i] is OutInt){a[i]=0;mod[i]=true;}
    mods=new[]{mod};
   }
   try{
    object value=raw.GetType().InvokeMember(name,mode,null,raw,a,mods,CultureInfo.InvariantCulture,null);
    for(int i=0;i<args.Length;i++)if(args[i] is OutInt dest)dest.value=Convert.ToInt32(a[i]);
    return Wrap(value);
   }catch(Exception ex){throw new Exception("SOLIDWORKS · "+name+" · "+ex.GetBaseException().Message,ex);}
 }
 public dynamic Property(string name,string index)=>Run(name,BindingFlags.GetProperty,index);
 public int Kind()=>Convert.ToInt32(Run("GetType",BindingFlags.InvokeMethod));
 public override bool TryInvokeMember(InvokeMemberBinder b,object[] args,out object r){r=Run(b.Name,BindingFlags.InvokeMethod,args);return true;}
 public override bool TryGetMember(GetMemberBinder b,out object r){r=Run(b.Name,BindingFlags.GetProperty);return true;}
 public override bool TrySetMember(SetMemberBinder b,object value){Run(b.Name,BindingFlags.SetProperty,value);return true;}
}
class OutInt {
 public int value;
 public override string ToString()=>value.ToString();
}
