// What Godot answers when it is asked about the classes of this test.
public partial class MethodsTest
{
    // One line for each method: name|flags (1 a method, 33 static, 5 a getter)|result|arguments|default values.
    // A value is type:class:hint:hint string:usage.
    private const string SampleMethods =
        "adder|1|25::0::6||[]\n" +
        "add|1|2::0::6|a=2::0::6, b=2::0::6|[]\n" +
        "any|1|0::0::131078|value=0::0::131078|[]\n" +
        "big_sum|1|2::0::6|a=2::0::6, b=2::0::6, c=2::0::6, d=2::0::6|[]\n" +
        "call_it|1|0::0::131078|callable=25::0::6, argument=2::0::6|[]\n" +
        "children|1|28::31:Node:6||[]\n" +
        "corners|1|36::0::6|box=16::0::6|[]\n" +
        "count|1|27::38:String;int:6|words=34::0::6|[]\n" +
        "darker|1|20::0::6|color=20::0::6, amount=3::0::6|[0.5]\n" +
        "describe|33|4::0::6|node=24:Node:0::6|[<null>]\n" +
        "doubled|1|28::31:int:6|values=28::31:int:6|[]\n" +
        "echo|1|24:Node:0::6|node=24:Node:0::6|[]\n" +
        "empties|1|4::0::6|list=28::0::6, text=4::0::6, numbers=30::0::6, map=27::0::6|[[], \"\", [], {  }]\n" +
        "fail|1|0::0::6||[]\n" +
        "flip|1|5::0::6|value=5::0::6|[]\n" +
        "get_affinity|5|2:MethodsSample.Elements:0::518||[]\n" +
        "get_current_state|5|2:MethodsSample.State:0::65542||[]\n" +
        "get_unlisted|5|2::0::6||[]\n" +
        "greet|1|4::0::6|name=4::0::6, times=2::0::6, loud=1::0::6|[\"world\", 1, false]\n" +
        "half|1|3::0::6|value=3::0::6|[]\n" +
        "make_counted|1|24:RefCounted:0::6||[]\n" +
        "make_data|1|24:MethodsData:0::6|amount=2::0::6|[]\n" +
        "mix|1|2:MethodsSample.Elements:0::518|a=2:MethodsSample.Elements:0::518, b=2:MethodsSample.Elements:0::518|[2]\n" +
        "mode|1|2::0::6|mode=2::0::6|[3]\n" +
        "moved|1|18::0::6|transform=18::0::6, by=9::0::6|[]\n" +
        "next|1|2:MethodsSample.State:0::65542|state=2:MethodsSample.State:0::65542|[]\n" +
        "not|1|1::0::6|value=1::0::6|[]\n" +
        "on_pressed|1|0::0::6||[]\n" +
        "on_toggled|1|0::0::6|on=1::0::6|[]\n" +
        "other_name|1|2::0::6||[]\n" +
        "parent|1|22::0::6|path=22::0::6|[]\n" +
        "read_data|1|2::0::6|data=24:MethodsData:0::6|[<null>]\n" +
        "reversed|1|28::0::6|values=28::0::6|[]\n" +
        "say|1|0::0::6|text=4::0::6|[]\n" +
        "secret|1|4::0::6||[]\n" +
        "set_affinity|1|0::0::6|value=2:MethodsSample.Elements:0::518|[]\n" +
        "set_current_state|1|0::0::6|value=2:MethodsSample.State:0::65542|[]\n" +
        "set_unlisted|1|0::0::6|value=2::0::6|[]\n" +
        "stretch|1|3::0::6|value=3::0::6, factor=3::0::6|[1.5]\n" +
        "sync|1|0::0::6||[]\n" +
        "tag|1|21::0::6|tag=21::0::6|[]\n" +
        "take_hit|1|0::0::6|amount=2::0::6|[]\n" +
        "total|1|2::0::6|numbers=30::0::6|[]\n" +
        "touch|1|0::0::6||[]\n" +
        "twice|33|2::0::6|value=2::0::6|[]\n" +
        "type_of|1|2::0::6|value=0::0::131078|[<null>]\n";

    private const string DataMethods =
        "triple|1|2::0::6||[]\n";

    private const string ChildMethods =
        "child_only|1|2::0::6||[]\n" +
        "child_sync|1|0::0::6||[]\n";

    private const string SampleConstants =
        "ANSWER=42 \n" +
        "BIG=1099511627776 \n" +
        "EARTH=4 Elements\n" +
        "FIRE=1 Elements\n" +
        "IDLE=0 State\n" +
        "MAX_SPEED=120 \n" +
        "RUNNING=1 State\n" +
        "WATER=2 Elements\n" +
        "WHEN_PAUSED=5 State\n" +
        "Elements: FIRE,WATER,EARTH (flags)\n" +
        "State: IDLE,RUNNING,WHEN_PAUSED\n";

    private const string SampleProperties =
        "current_state|2|2|Idle:0,Running:1,When Paused:5|65542|MethodsSample.State\n" +
        "affinity|2|6|Fire:1,Water:2,Earth:4|518|MethodsSample.Elements\n" +
        "unlisted|2|2|A:0,B:1|6|\n";

    // What typed_calls of the helper script returns, one line for each call.
    private const string TypedCalls =
        "5\n" +
        "42\n" +
        "hello world\n" +
        "HELLO YOUHELLO YOU\n" +
        "3.0\n" +
        "8.0\n" +
        "1103511627973\n" +
        "2.5\n" +
        "true\n" +
        "true\n" +
        "3\n" +
        "5\n" +
        "3\n" +
        "true\n" +
        "true\n" +
        "2\n" +
        "21\n" +
        "7\n" +
        "-1\n" +
        "nothing\n" +
        "Other\n" +
        "text\n" +
        "0\n" +
        "5\n" +
        "[2, 4, 6]\n" +
        "{ \"a\": 2, \"b\": 1 }\n" +
        "[3.0, \"two\", 1]\n" +
        "true\n" +
        "[(1.0, 2.0, 3.0), (2.0, 3.0, 4.0)]\n" +
        "6\n" +
        "0 '' 0 0\n" +
        "1 'x' 2 1\n" +
        "15\n" +
        "42\n" +
        "tagged\n" +
        "a/b/..\n" +
        "(2.0, 1.0)\n" +
        "(1.0, 2.0, 3.0)\n" +
        "(0.5, 0.5, 0.5, 1.0)\n" +
        "5\n";

    // What dynamic_calls of the helper script returns.
    private const string DynamicCalls =
        "5\n" +
        "hello world\n" +
        "hello x\n" +
        "3.0\n" +
        "3\n" +
        "true\n" +
        "2\n" +
        "-1\n" +
        "4\n" +
        "0\n" +
        "[1, 2]\n" +
        "[8, 10]\n" +
        "6\n" +
        "0 '' 0 0\n" +
        "private\n" +
        "9\n" +
        "2\n" +
        "8\n" +
        "true\n" +
        "false\n" +
        "false\n";
}
