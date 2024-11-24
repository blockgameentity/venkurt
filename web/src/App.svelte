<script lang="ts">
  function sendSupportMsg()
  {
    // @ts-ignore
    window.external.sendMessage("support")
  }

  function getInstalls()
  {
    // @ts-ignore
    window.external.sendMessage('findDiscord');
  }

  function updateContent() {
    const radioContainer = document.querySelector('.radio-container');
    if (radioContainer) {
      radioContainer.innerHTML = inputEle;
    }
  }

  let inputEle = '';

  // @ts-ignore
  window.external.receiveMessage(message => {
    if (message.endsWith("*"))
    {
      // @ts-ignore
      message.substring(0, message.length - 1).split("*").forEach(a => {
        let dir = a.substring(0, a.indexOf("|"));
        let patched = a.substring(a.indexOf("|") + 1);

        inputEle += '<label style="float: right;"><Input type="radio" id="' +  dir + '" name="group" class="' + patched + '" style="clear: both;" />' + dir + '<br></label>'
      });

      updateContent();
    }
  });

  document.addEventListener('DOMContentLoaded', getInstalls);
</script>

<main>
  <h1 class="title">ven<div class="kurter">kurt</div></h1>

  <div class="row">
    <div class="radio-container"></div>
    <button class="btn main-btn">install</button>
  </div>

  <!-- svelte-ignore a11y-invalid-attribute -->
  <!-- svelte-ignore a11y-click-events-have-key-events -->
  <!-- svelte-ignore a11y-no-static-element-interactions -->
  <!-- svelte-ignore a11y-missing-attribute -->
  <a on:click={sendSupportMsg} class="credit">support</a>
</main>

<style lang="scss">
  @font-face{
    font-family: 'JetBrainsMono';
    src: url('https://cdn.jsdelivr.net/gh/JetBrains/JetBrainsMono/web/woff2/JetBrainsMono-Regular.woff2') format('woff2'),
      url('https://cdn.jsdelivr.net/gh/JetBrains/JetBrainsMono/web/woff/JetBrainsMono-Regular.woff') format('woff'),
      url('https://cdn.jsdelivr.net/gh/JetBrains/JetBrainsMono/ttf/JetBrainsMono-Regular.ttf') format('truetype');
    font-weight: 400;
    font-style: normal;
  }

  * {
    user-select: none;
    -ms-user-select: none;
    -moz-user-select: none;
    -webkit-user-select: none;

    font-family: 'JetBrainsMono';
  }

  button {
    outline: none;
  }

  .main-btn {
    margin: 24px;
  }

  .row {
    display: flex;
    flex-direction: column;
    justify-content: center;
    align-items: center;
    height: 100vh;
  }

  .radio-container {
    display: flex;
    flex-direction: column;
  }

  .title {
    position: absolute;
    bottom: 1;
    right: 1;
    font-family: 'JetBrainsMono';

    will-change: filter;
    transition: filter 300ms;
  }

  .kurter {
    display: inline-block;
    will-change: color;
    transition: color 300ms;
  }

  .title:hover {
    filter: drop-shadow(0em 0em 1em #eebac5);
  }

  .title:hover .kurter {
    color: #eebac5;
  }

  .credit {
    position: absolute;
    bottom: 0;
    right: 0;
    margin-right: 15px;
    margin-bottom: 10px;
    font-family: 'JetBrainsMono';

    text-decoration: none;
    color: rgba(255, 255, 255, 0.87);
    cursor: pointer;
  }
</style>
