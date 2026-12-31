# 走马 ZOUMA 0.12.0 · 中英文界面 / Language

## 切换界面语言

1. 完整解压正式包。先退出其他 0.11 窗口，再双击本目录中的 Zouma.exe。已有工具栏按钮仍会启动原来的程序。
2. 在小窗口右上角点「设置」。在顶部找到「语言 / Language」。首次默认为「跟随系统 / System default」。
3. 选择「简体中文」或「English」。选择后自动保存。完全退出走马并再次打开，无需重启 CAD。
4. 恢复「跟随系统」时，下次启动会读取 Windows 当前用户的显示语言。中文显示环境使用简体中文，其余环境使用英文。区域、时区和小数格式不参与选择。

![中文设置](../docs/language-zh.png)

## Change the interface language

1. Extract the full ZIP. Close other 0.11 panels and launch Zouma.exe from the extracted folder. Existing toolbar buttons still launch the earlier copy.
2. Select **设置 / Settings** at the top right, then find **语言 / Language** above the settings pages.
3. Choose **English**, **简体中文** or **跟随系统 / System default**. The selection is saved immediately. Exit and reopen ZOUMA to apply it. CAD can stay open.
4. System default reads the Windows display language at startup. All Chinese variants use Simplified Chinese. Other languages use English.

![Settings in English](../docs/language-en.png)

## 试用范围 / Scope

- 界面语言只涉及显示。既有 0.11 个人库与偏好沿用原位置。首次使用新版时会尝试从旧库导入个人数据，请保留旧目录。试用时建议先用测试副本。
- 零件和实例名称、CAD 属性、库数据、材料原值、文件名、路径与 CSV 字段保持原样。
- CAD、宏、Windows 文件对话框和外部程序的原生提示可能保留原语言。原有详细教程仍以中文为主。
- Keep the old library for migration and existing CAD references. Use one copy at a time. Test with a sample assembly first.
- CAD and instance names, original properties, library entries, material values, filenames and CSV fields are unchanged.
- CAD, macro, Windows and external messages may use their own language. Existing detailed manuals are in Chinese.

![Batch placement](../docs/batch-en.png)


## Add the CATIA V5 macro

1. Open one CATIA session. In ZOUMA, go to Settings and click **Add macro** on the CATIA V5 card.
2. When you see **Library ready**, press Alt+F8 in CATIA and run Zouma.CATScript. To add a toolbar button, open Tools → Customize → Commands → Macros and drag the script to your toolbar once.
3. If you see **File ready**, click **Repair macro** with CATIA open. If needed, click **Advanced → Copy path**. In the target CATIA session, use Alt+F8 → Macro libraries → Directories. If the folder is missing, choose Add existing library and paste the path.

**Check status** reads both the script and the CATIA default library list. Use **Repair macro** if either is missing. If the clipboard stays busy, the path remains selected for manual copying. **Uninstall macro** removes the stable script and route and unregisters the dedicated folder. Shared and custom folders stay registered. **Clean up preview 011** targets the old preview only. Toolbar buttons are managed in CATIA.

## CATIA assembly target

Follow active uses the blue assembly in the tree. Lock holds it while you select geometry elsewhere. Pick chooses and locks an assembly. Clear Follow active to insert at the root. XYZ is local to the target. Changes to a shared subassembly affect every occurrence. Patterns of existing parts stay with the source.

## Compact panel and group correction

Use Ctrl+F for search and categories. Open Material & files for mass and file settings. Batch is beside By hole. Open ••• for By XYZ, CATIA preselection and the assembly-only Replace and BOM tools.

Select the first hole and mounting face. Choose Single, Circle, Linear or Grid. For a circle pick a separate center axis. For a grid enter the two counts and pitches. The count includes the first hole. Click Insert once. Use Flip group to reverse the new parts along their own axes. Delete group retains the references and settings. Next hole ends correction. Correct before making other edits. CATPart rebuilds the group, so feature references change. SOLIDWORKS group edits have not been verified on live models. To work with an existing part, use the separate pattern tabs.

CATIA activates the new leaf occurrences without changing the assembly opening preference. Inactive older items stay inactive. Both socket head cap screw families now include M2 and M2.5.

## Direction and placement in CATIA

Check the active document and dimensions before inserting. Quick assembly commands run immediately. A small bore triggers an inline warning for single inserts. Batch placement still blocks undersized holes.

Use Mount on to group CATPart inserts by name under 走马标准件. You can pick a target or type a name. Old groups remain in place. The BOM still covers assemblies only. In Settings, open Color to change or disable the default green (#00C878) for future placements.

The panel shows Part or Assembly when connected. Replace and BOM are available in assemblies only. In CATIA, click Pick hole or Pick face first, then select the geometry. Press Esc to cancel. Check Read existing selection to use the earlier workflow. In By XYZ, use Pick point for a vertex or point. SOLIDWORKS still reads your existing selection.

In CATPart, pick a face on an explicit volume or the volume in the tree. A native circular or rectangular pattern stays in the original geometrical set. Double-click the pattern in CATIA to edit the count or linear pitch. For independent copies, uncheck the native option. If some positions are occupied, only missing copies are added in the source set. Check the count before clicking Create. Patterns now run immediately and show elapsed time. Side fasteners rotate with the seed. Axial fasteners remain axial.

Pick a cylindrical bore wall and a mounting plane for a direction hint. The panel shows a schematic, not an interference check. To correct a single hole placement before making further edits, click Flip part. To remove just this placement, click Delete part. The panel retains the hole, face, direction and offset. In CATPart it replaces the newly created explicit volume. In CATProduct it repositions the instance.

Bind Zouma.CATScript once for stable releases. Preview buttons remain separate. From 0.12.0, open Settings → Updates → Check now. Choose Update now to download and verify a Windows release and restart ZOUMA in place. Existing CATIA and SOLIDWORKS buttons for this folder keep working. Backups are in .ZoumaUpdates. If you manually change folders, exit the previous panel, run the new Zouma.exe once and rebind SOLIDWORKS to CAD/SOLIDWORKS/Zouma.swp in that folder.

## CATPart counts in 0.12.0

Select the mounting target before placing fasteners. ZOUMA groups batches by mount, specification and material. Reconnecting checks the model without writing. Select Check qty beside the document name to update group names, then save the part yourself. The count includes the pattern seed once. Unmarked older sets are excluded. Check overlapping geometry and suppressed positions manually. Only CATIA part documents support this feature.
