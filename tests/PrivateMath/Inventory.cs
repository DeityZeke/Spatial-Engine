using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;

static partial class Checks
{
    static readonly Dictionary<short,OpCode> Codes=typeof(OpCodes).GetFields()
        .Where(f=>f.FieldType==typeof(OpCode)).Select(f=>(OpCode)f.GetValue(null)!)
        .ToDictionary(o=>o.Value);

    // Tokens are module-local. Compare their targets, retaining all other operand bits.
    static string Canonical(MethodBase m)
    {
        var body=m.GetMethodBody()!;
        var code=body.GetILAsByteArray()!;
        using var reader=new BinaryReader(new MemoryStream(code));
        var s=new StringBuilder();
        s.AppendLine($"{body.MaxStackSize} {body.InitLocals} {body.ExceptionHandlingClauses.Count}");
        foreach(var local in body.LocalVariables)s.AppendLine(local.ToString());
        while(reader.BaseStream.Position<code.Length)
        {
            short value=reader.ReadByte();
            if(value==254)value=unchecked((short)(0xfe00|reader.ReadByte()));
            var op=Codes[value];
            s.Append(op.Name).Append(' ');
            switch(op.OperandType)
            {
                case OperandType.InlineField:
                case OperandType.InlineMethod:
                case OperandType.InlineType:
                case OperandType.InlineTok:
                    var target=m.Module.ResolveMember(reader.ReadInt32())!;
                    s.Append(target.DeclaringType).Append(' ').Append(target);
                    break;
                case OperandType.InlineNone:break;
                case OperandType.ShortInlineVar:
                case OperandType.ShortInlineI:
                case OperandType.ShortInlineBrTarget:s.Append(reader.ReadByte());break;
                case OperandType.InlineVar:s.Append(reader.ReadInt16());break;
                case OperandType.InlineI:
                case OperandType.ShortInlineR:
                case OperandType.InlineBrTarget:s.Append(reader.ReadInt32());break;
                case OperandType.InlineI8:
                case OperandType.InlineR:s.Append(reader.ReadInt64());break;
                default:throw new NotSupportedException(op.Name);
            }
            s.AppendLine();
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s.ToString())));
    }

    static void Inventory()
    {
        const BindingFlags api=BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly|BindingFlags.Public;
        foreach(var type in new[]{typeof(GridPoint),typeof(N.GridPoint),typeof(RoomPoint),typeof(Site)})
        {
            var a=type.Assembly;
            Console.WriteLine($"library {a.FullName} {new FileInfo(a.Location).Length} bytes {a.GetTypes().Length} types");
            foreach(var r in a.GetReferencedAssemblies().OrderBy(x=>x.Name))Console.WriteLine($"needs {r.FullName}");
            foreach(var f in a.GetCustomAttributes<InternalsVisibleToAttribute>().OrderBy(x=>x.AssemblyName))
                Console.WriteLine($"friend {f.AssemblyName}");
            foreach(var t in a.GetExportedTypes().OrderBy(x=>x.FullName))
            {
                Console.WriteLine($"type {t.FullName} {t.BaseType} {t.Attributes}");
                foreach(var member in t.GetMembers(api).OrderBy(x=>x.ToString()))
                    Console.WriteLine($"{member.MemberType} {member}");
            }
        }
        foreach(var t in new[]{typeof(CellRayStepper),Next})
        {
            foreach(var m in t.GetMembers(api|BindingFlags.NonPublic).OfType<MethodBase>().OrderBy(m=>m.ToString()))
                Console.WriteLine($"stepper {t} {m} {Canonical(m)}");
        }
    }
}
