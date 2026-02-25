var connection = new signalR.HubConnectionBuilder().withUrl('/hubs/chat').build();

async function start(){
    try{ await connection.start(); }catch(err){ setTimeout(start,1000);} }

function renderMessage(email, content, isCurrent, attachment, attachmentName){
    var wrapper = document.createElement('div');
    wrapper.classList.add('d-flex','mb-2');
    wrapper.classList.add(isCurrent ? 'justify-content-end' : 'justify-content-start');

    var bubble = document.createElement('div');
    bubble.classList.add('message');
    bubble.classList.add(isCurrent ? 'my-message' : 'other-message');
    bubble.innerHTML = '<small class="text-muted">'+email+'</small><div>'+content+'</div>';
    if(attachment){
        var fileDiv = document.createElement('div');
        var link = document.createElement('a');
        link.classList.add('badge','bg-secondary','mt-1');
        link.innerHTML = '&#128206; '+attachmentName;
        link.href = '/Chat/Download?file='+encodeURIComponent(attachment)+'&name='+encodeURIComponent(attachmentName);
        fileDiv.appendChild(link);
        bubble.appendChild(fileDiv);
    }

    wrapper.appendChild(bubble);
    var messages = document.getElementById('messages');
    if(messages){
        messages.appendChild(wrapper);
        messages.scrollTop = messages.scrollHeight;
    }
}

connection.on('ReceiveMessage', function (msg) {
    var area = document.getElementById('chatArea');
    var current = area ? area.dataset.userId : '';
    renderMessage(msg.senderEmail, msg.content, msg.senderId === current, msg.attachment, msg.attachmentName);
});

connection.on('ChatAdded', function(data){
    addChat(data.chatId, data.displayName);
    connection.invoke('JoinChat', data.chatId);
    if(!chatData[data.chatId]){
        chatData[data.chatId] = { name: data.displayName, creatorId: data.creatorId || '', isSystem: false };
    }
});

connection.on('ChatRemoved', function(data){
    removeChat(data.chatId);
    connection.invoke('LeaveChat', data.chatId);
});

connection.on('ChatUpdated', function(data){
    var li = document.querySelector('#chatList li[data-chat-id="'+data.chatId+'"] a');
    if(li){ li.textContent = data.displayName; }
    if(!chatData[data.chatId]){
        chatData[data.chatId] = { name: data.displayName };
    } else {
        chatData[data.chatId].name = data.displayName;
    }
    var area = document.getElementById('chatArea');
    if(area.dataset.chatId == data.chatId){
        document.getElementById('chatTitle').textContent = data.displayName;
    }
});

start();

async function loadMessages(id){
    var resp = await fetch('/Chat/Messages?chatId='+id, {headers:{'X-Requested-With':'XMLHttpRequest'}});
    if(!resp.ok) return;
    var data = await resp.json();
    var messages = document.getElementById('messages');
    messages.innerHTML = '';
    var area = document.getElementById('chatArea');
    var current = area ? area.dataset.userId : '';
    if(data.messages.length === 0 && data.readOnly){
        var p = document.createElement('p');
        p.classList.add('text-center','text-muted','mt-3');
        p.textContent = 'Currently you have no notifications';
        messages.appendChild(p);
    }else{
        data.messages.forEach(function(m){
            renderMessage(m.senderEmail, m.content, m.senderId === current, m.attachment, m.attachmentName);
        });
    }
    if(area){
        area.dataset.chatId = id;
        area.dataset.readonly = data.readOnly.toString();
    }
    var form = document.getElementById('sendForm');
    if(form){
        form.style.display = data.readOnly ? 'none' : 'flex';
    }
}

function bindChatLinks(){
    document.querySelectorAll('#chatList li').forEach(function(li){
        var a = li.querySelector('a');
        if(a){
            a.addEventListener('click', function(ev){
                ev.preventDefault();
                selectChat(li.dataset.chatId);
            });
        }
    });
}

async function selectChat(id){
    document.querySelectorAll('#chatList li').forEach(function(li){
        li.classList.toggle('active', li.dataset.chatId == id);
    });
    await loadMessages(id);
    var info = chatData[id];
    var title = document.getElementById('chatTitle');
    title.textContent = info ? info.name : '';
    var btn = document.getElementById('modifyChatBtn');
    var area = document.getElementById('chatArea');
    var currentUser = area.dataset.userId;
    if(info && !info.isSystem && info.creatorId === currentUser && !(info.members && info.members.length === 2)){
        btn.style.display = 'inline-block';
    }else{
        btn.style.display = 'none';
    }
}

var form = document.getElementById('sendForm');
var fileInput = document.getElementById('fileInput');
var attachIndicator = document.getElementById('attachIndicator');
var selectedFile = null;
if(fileInput){
    fileInput.addEventListener('change', function(){
        selectedFile = this.files[0] || null;
        if(attachIndicator){
            attachIndicator.style.display = selectedFile ? 'inline-block' : 'none';
        }
    });
}
if(form){
    form.addEventListener('submit', async function(e){
        e.preventDefault();
        var area = document.getElementById('chatArea');
        if(area.dataset.readonly === 'true') return;
        var chatId = area.dataset.chatId;
        var message = document.getElementById('messageInput').value;
        var path = null;
        var name = null;
        if(selectedFile){
            var fd = new FormData();
            fd.append('file', selectedFile);
            var resp = await fetch('/Chat/UploadAttachment', {method:'POST', body: fd});
            if(resp.ok){
                var data = await resp.json();
                path = data.path;
                name = data.name;
            }
        }
        connection.invoke('SendMessage', parseInt(chatId), message, path, name);
        document.getElementById('messageInput').value = '';
        if(fileInput){ fileInput.value = ''; }
        selectedFile = null;
        if(attachIndicator){ attachIndicator.style.display = 'none'; }
    });
}

var privateForm = document.querySelector('#startPrivateModal form');
if(privateForm){
    privateForm.addEventListener('submit', async function(e){
        e.preventDefault();
        var formData = new FormData(privateForm);
        var resp = await fetch(privateForm.action, {method:'POST', body: formData, headers:{'X-Requested-With':'XMLHttpRequest'}});
        if(resp.ok){
            var data = await resp.json();
            addChat(data.chatId, data.displayName);
            connection.invoke('JoinChat', data.chatId);
            selectChat(data.chatId);
            bootstrap.Modal.getInstance(document.getElementById('startPrivateModal')).hide();
        }
    });
}

var groupForm = document.getElementById('createGroupForm');
if(groupForm){
    groupForm.addEventListener('submit', async function(e){
        e.preventDefault();
        var fd = new FormData(groupForm);
        var resp = await fetch(groupForm.action, {method:'POST', body: fd, headers:{'X-Requested-With':'XMLHttpRequest'}});
        if(resp.ok){
            var data = await resp.json();
            addChat(data.chatId, data.displayName);
            chatData[data.chatId] = {name: data.displayName, creatorId: document.getElementById('chatArea').dataset.userId, isSystem:false, members:[document.getElementById('chatArea').dataset.userId]};
            connection.invoke('JoinChat', data.chatId);
            selectChat(data.chatId);
            bootstrap.Modal.getInstance(document.getElementById('createGroupModal')).hide();
            groupForm.reset();
        }
    });
}

var modifyForm = document.getElementById('modifyChatForm');
var deleteBtn = document.getElementById('deleteChatBtn');
if(modifyForm){
    modifyForm.addEventListener('submit', async function(e){
        e.preventDefault();
        var fd = new FormData(modifyForm);
        var resp = await fetch(modifyForm.action, {method:'POST', body: fd, headers:{'X-Requested-With':'XMLHttpRequest'}});
        if(resp.ok){
            var data = await resp.json();
            if(chatData[data.chatId]){
                chatData[data.chatId].name = data.displayName;
                chatData[data.chatId].members = Array.from(modifyForm.querySelectorAll('#modifyChatUsers input[type=checkbox]:checked')).map(o=>o.value);
            }
            var link = document.querySelector('#chatList li[data-chat-id="'+data.chatId+'"] a');
            if(link) link.textContent = data.displayName;
            document.getElementById('chatTitle').textContent = data.displayName;
            bootstrap.Modal.getInstance(document.getElementById('modifyChatModal')).hide();
        }
    });
}
if(deleteBtn){
    deleteBtn.addEventListener('click', async function(){
        var id = document.getElementById('modifyChatId').value;
        var resp = await fetch('/Chat/Delete?id='+id, {method:'POST', headers:{'X-Requested-With':'XMLHttpRequest'}});
        if(resp.ok){
            removeChat(id);
            bootstrap.Modal.getInstance(document.getElementById('modifyChatModal')).hide();
        }
    });
}

var modifyBtn = document.getElementById('modifyChatBtn');
if(modifyBtn){
    modifyBtn.addEventListener('click', function(){
        var area = document.getElementById('chatArea');
        var id = area.dataset.chatId;
        var info = chatData[id];
        if(!info) return;
        document.getElementById('modifyChatId').value = id;
        document.getElementById('modifyChatName').value = info.name;
        var usersDiv = document.getElementById('modifyChatUsers');
        Array.from(usersDiv.querySelectorAll('input[type=checkbox]')).forEach(function(cb){
            cb.checked = info.members && info.members.indexOf(cb.value) >= 0;
        });
    });
}

function addChat(id, name){
    var li = document.createElement('li');
    li.classList.add('list-group-item');
    li.dataset.chatId = id;
    var a = document.createElement('a');
    a.href = '/Chat?chatId='+id;
    a.classList.add('text-decoration-none','text-dark');
    a.textContent = name;
    li.appendChild(a);
    document.getElementById('chatList').appendChild(li);
    a.addEventListener('click', function(e){
        e.preventDefault();
        selectChat(id);
    });
}

function removeChat(id){
    var li = document.querySelector('#chatList li[data-chat-id="'+id+'"]');
    if(li){
        li.remove();
    }
    if(chatData[id]){ delete chatData[id]; }
    var area = document.getElementById('chatArea');
    if(area.dataset.chatId == id){
        area.dataset.chatId = 0;
        document.getElementById('messages').innerHTML = '';
        document.getElementById('chatTitle').textContent = '';
        document.getElementById('modifyChatBtn').style.display = 'none';
    }
}

document.addEventListener('DOMContentLoaded', function(){
    bindChatLinks();
    var area = document.getElementById('chatArea');
    if(area && area.dataset.chatId && area.dataset.chatId !== '0'){
        selectChat(area.dataset.chatId);
    }
});
