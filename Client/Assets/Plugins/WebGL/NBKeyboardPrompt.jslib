mergeInto(LibraryManager.library, {
  NBKeyboardPrompt_Show: function (gameObjectNamePtr, callbackMethodPtr, titlePtr, defaultValuePtr) {
    try {
      var goName = UTF8ToString(gameObjectNamePtr);
      var callback = UTF8ToString(callbackMethodPtr);
      var title = UTF8ToString(titlePtr);
      var def = UTF8ToString(defaultValuePtr);

      // 注意：prompt 会触发移动端系统键盘，是 WebGL 上最稳的“拉起键盘”方式之一（无需额外插件）
      var result = window.prompt(title || "Input", def || "");

      // 用户取消时 result 为 null：统一回传空串（业务可自行判断是否覆盖）
      if (result === null || result === undefined) result = "";

      // 向 Unity 回调
      if (typeof SendMessage !== "undefined") {
        SendMessage(goName, callback, result);
      }
    } catch (e) {
      // 出错也回传空串，避免业务卡住
      try {
        var goName2 = UTF8ToString(gameObjectNamePtr);
        var callback2 = UTF8ToString(callbackMethodPtr);
        if (typeof SendMessage !== "undefined") {
          SendMessage(goName2, callback2, "");
        }
      } catch (e2) {}
    }
  }
});

