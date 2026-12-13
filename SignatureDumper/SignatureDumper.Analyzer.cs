using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace SignatureDumper
{
    public partial class AssemblySignatureDumper
    {
        private TypeSignatureInfo AnalyzeType(Type type)
        {
            var info = new TypeSignatureInfo
            {
                Namespace = type.Namespace ?? "<global>",
                Name = GetTypeName(type),
                RawTypeName = type.Name,
                FullName = type.FullName ?? type.Name
            };

            try
            {
                if (type.IsPublic || type.IsNestedPublic) info.AccessModifiers = "public";
                else if (type.IsNestedPrivate) info.AccessModifiers = "private";
                else if (type.IsNestedFamily) info.AccessModifiers = "protected";
                else if (type.IsNestedAssembly || type.IsNotPublic) info.AccessModifiers = "internal";
                else if (type.IsNestedFamORAssem) info.AccessModifiers = "protected internal";
                else if (type.IsNestedFamANDAssem) info.AccessModifiers = "private protected";
                else info.AccessModifiers = "internal";
            }
            catch { info.AccessModifiers = "public"; }

            try
            {
                if (type.IsEnum)
                {
                    info.Kind = "enum";
                    foreach (var name in Enum.GetNames(type))
                    {
                        try
                        {
                            var val = Convert.ChangeType(Enum.Parse(type, name), Enum.GetUnderlyingType(type));
                            info.EnumMembers.Add($"{name} = {val}");
                        }
                        catch
                        {
                            info.EnumMembers.Add(name);
                        }
                    }
                    return info;
                }
            }
            catch { }

            try
            {
                if (type.IsInterface) info.Kind = "interface";
                else if (typeof(Delegate).IsAssignableFrom(type)) info.Kind = "delegate";
                else if (type.IsValueType) info.Kind = "struct";
                else info.Kind = "class";
            }
            catch { info.Kind = "class"; }

            try
            {
                if (type.IsAbstract && type.IsSealed) info.AccessModifiers += " static";
                else if (type.IsAbstract && !type.IsInterface) info.AccessModifiers += " abstract";
                else if (type.IsSealed && !type.IsValueType) info.AccessModifiers += " sealed";
            }
            catch { }

            try
            {
                if (type.BaseType != null && type.BaseType != typeof(object) && type.BaseType != typeof(ValueType))
                {
                    info.BaseType = GetTypeName(type.BaseType);
                }
            }
            catch { }

            try
            {
                foreach (var iface in type.GetInterfaces())
                {
                    try { info.Interfaces.Add(GetTypeName(iface)); } catch { }
                }
            }
            catch { }

            BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

            try
            {
                foreach (var field in type.GetFields(flags))
                {
                    try
                    {
                        if (field.IsSpecialName) continue;
                        string mods = GetFieldModifiers(field);
                        string fType = GetTypeName(field.FieldType);
                        string val = "";
                        if (field.IsLiteral && !field.IsInitOnly)
                        {
                            try { val = $" = {field.GetRawConstantValue()}"; } catch { }
                        }
                        info.Fields.Add($"{mods} {fType} {field.Name}{val};");
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                foreach (var prop in type.GetProperties(flags))
                {
                    try
                    {
                        string pType = GetTypeName(prop.PropertyType);
                        var getMethod = prop.GetGetMethod(true);
                        var setMethod = prop.GetSetMethod(true);
                        bool isStatic = (getMethod != null && getMethod.IsStatic) || (setMethod != null && setMethod.IsStatic);
                        string staticMod = isStatic ? "static " : "";

                        string getStr = getMethod != null ? (getMethod.IsPublic ? "get; " : $"{GetMethodAccess(getMethod)} get; ") : "";
                        string setStr = setMethod != null ? (setMethod.IsPublic ? "set; " : $"{GetMethodAccess(setMethod)} set; ") : "";
                        string access = getMethod != null ? GetMethodAccess(getMethod) : (setMethod != null ? GetMethodAccess(setMethod) : "public");

                        info.Properties.Add($"{access} {staticMod}{pType} {prop.Name} {{ {getStr}{setStr}}}");
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                foreach (var ev in type.GetEvents(flags))
                {
                    try
                    {
                        string eType = GetTypeName(ev.EventHandlerType);
                        info.Events.Add($"public event {eType} {ev.Name};");
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                foreach (var ctor in type.GetConstructors(flags))
                {
                    try
                    {
                        string access = GetMethodAccess(ctor);
                        string paramsStr = string.Join(", ", ctor.GetParameters().Select(FormatParameter));
                        info.Constructors.Add($"{access} {info.Name}({paramsStr});");
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                foreach (var method in type.GetMethods(flags))
                {
                    try
                    {
                        if (method.IsSpecialName) continue;
                        string access = GetMethodAccess(method);
                        string mods = GetMethodModifiers(method);
                        string retType = GetTypeName(method.ReturnType);
                        string paramsStr = string.Join(", ", method.GetParameters().Select(FormatParameter));
                        string genArgs = method.IsGenericMethod ? $"<{string.Join(", ", method.GetGenericArguments().Select(t => t.Name))}>" : "";

                        info.Methods.Add($"{access}{mods} {retType} {method.Name}{genArgs}({paramsStr});");
                    }
                    catch { }
                }
            }
            catch { }

            return info;
        }

        private string FormatParameter(ParameterInfo p)
        {
            string prefix = "";
            if (p.IsOut) prefix = "out ";
            else if (p.ParameterType.IsByRef) prefix = "ref ";
            else if (p.GetCustomAttributes(typeof(ParamArrayAttribute), false).Any()) prefix = "params ";

            string typeName = GetTypeName(p.ParameterType.IsByRef ? p.ParameterType.GetElementType() : p.ParameterType);
            string def = "";

            if (p.HasDefaultValue)
            {
                if (p.DefaultValue == null) def = " = null";
                else if (p.DefaultValue is string s) def = $" = \"{s}\"";
                else if (p.DefaultValue is bool b) def = $" = {(b ? "true" : "false")}";
                else def = $" = {p.DefaultValue}";
            }

            return $"{prefix}{typeName} {p.Name}{def}";
        }

        private string GetFieldModifiers(FieldInfo f)
        {
            string access = f.IsPublic ? "public" : (f.IsPrivate ? "private" : (f.IsFamily ? "protected" : "internal"));
            if (f.IsLiteral) return $"public const";
            if (f.IsStatic && f.IsInitOnly) return $"{access} static readonly";
            if (f.IsStatic) return $"{access} static";
            if (f.IsInitOnly) return $"{access} readonly";
            return access;
        }

        private string GetMethodAccess(MethodBase m)
        {
            if (m.IsPublic) return "public";
            if (m.IsPrivate) return "private";
            if (m.IsFamily) return "protected";
            if (m.IsAssembly) return "internal";
            if (m.IsFamilyOrAssembly) return "protected internal";
            return "internal";
        }

        private string GetMethodModifiers(MethodBase m)
        {
            var parts = new List<string>();
            if (m.IsStatic) parts.Add("static");
            if (m.IsAbstract) parts.Add("abstract");
            else if (m.IsVirtual && !m.IsFinal) parts.Add("virtual");
            return parts.Count > 0 ? " " + string.Join(" ", parts) : "";
        }

        private string GetTypeName(Type t)
        {
            if (t == null) return "void";
            try
            {
                if (t == typeof(void)) return "void";
                if (t == typeof(int)) return "int";
                if (t == typeof(long)) return "long";
                if (t == typeof(short)) return "short";
                if (t == typeof(byte)) return "byte";
                if (t == typeof(bool)) return "bool";
                if (t == typeof(float)) return "float";
                if (t == typeof(double)) return "double";
                if (t == typeof(string)) return "string";
                if (t == typeof(object)) return "object";

                if (t.IsGenericType)
                {
                    string genericName = t.Name.Split('`')[0];
                    var typeArgs = string.Join(", ", t.GetGenericArguments().Select(GetTypeName));
                    return $"{genericName}<{typeArgs}>";
                }

                return t.Name;
            }
            catch
            {
                try { return t.Name; } catch { return "object"; }
            }
        }
    }
}
