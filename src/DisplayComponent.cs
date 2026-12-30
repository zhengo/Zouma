partial class Store {
 internal int InactiveCount;
}
partial class Catia {
 // The insertion APIs return each new leaf occurrence. Never activate
 // the root, change global settings or load unrelated assembly branches.
 void DisplayComponent(object occurrence){
  CheckDoc();
  dynamic leaf=occurrence;
  try{
   leaf.ActivateDefaultShape();
   if(string.IsNullOrWhiteSpace((string)leaf.GetActiveShapeName()))store.InactiveCount++;
  }catch{store.InactiveCount++;}
  Paint(occurrence,ActiveTint);
 }
}
