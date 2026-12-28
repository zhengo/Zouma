using System;
using System.Reflection;
using System.Dynamic;
using System.Runtime.InteropServices;
using System.Linq;
using System.Globalization;
class V5 : DynamicObject {
 internal readonly object Raw;
 V5(object o){Raw=o;}
 public static object session;
 public static dynamic Connect()=>new V5(session??Marshal.GetActiveObject("CATIA.Application"));
 public static object Unwrap(object o)=>o is V5 v?v.Raw:o;
 public double[] Values(string method,int count){
   var args=new object[]{new object[count]};
   var mod=new ParameterModifier(1);mod[0]=true;
   Raw.GetType().InvokeMember(method,BindingFlags.InvokeMethod,null,Raw,args,new[]{mod},CultureInfo.InvariantCulture,null);
   return ((Array)args[0]).Cast<object>().Select(Convert.ToDouble).ToArray();
 }
 object Call(string key, BindingFlags flags, params object[] args) {
   try {
     var a=args.Select(Unwrap).ToArray();
     var res=Raw.GetType().InvokeMember(key,flags,null,Raw,a,CultureInfo.InvariantCulture);
     return res!=null && Marshal.IsComObject(res)?new V5(res):res;
   } catch(Exception ex){throw new InvalidOperationException(key+" · "+ex.GetBaseException().Message,ex);}
 }
 public override bool TryInvokeMember(InvokeMemberBinder b,object[] a,out object r){r=Call(b.Name,BindingFlags.InvokeMethod,a);return true;}
 public override bool TryGetMember(GetMemberBinder b,out object r){r=Call(b.Name,BindingFlags.GetProperty);return true;}
 public override bool TrySetMember(SetMemberBinder b,object v){Call(b.Name,BindingFlags.SetProperty,v);return true;}
}
