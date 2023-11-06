function getQueryParam(name) {
  var search = getSearch()
  if (search === "") {
    return ""
  }

  var params = new URLSearchParams(search)
  if (params.has(name)) {
    return params.get(name)
  }

  return ""
}

function getSearch() {
  // Dima: itch.io solution - game is running inside iframe
  var hasAncestorOrigins = Array.from(window.location.ancestorOrigins).length > 0
  var href = document.referrer !== "" && hasAncestorOrigins ? document.referrer : window.location.href
  var indexOfQuestionMark = href.indexOf("?")

  if (indexOfQuestionMark === -1) {
    return ""
  }

  return href.substring(indexOfQuestionMark)
}

Module.getQueryParam = getQueryParam
