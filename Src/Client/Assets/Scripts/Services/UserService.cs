using Common;
using Network;
using SkillBridge.Message;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static UnityEditor.PlayerSettings;

namespace Assets.Scripts.Services
{
    class UserService : Singleton<UserService>, IDisposable
    {
        // 监听注册信息
        public UnityEngine.Events.UnityAction<Result, string> OnRegister;
        public UnityEngine.Events.UnityAction<Result, string> OnLogin;
        NetMessage pendingMessage;
        public UserService()
        {
            NetClient.Instance.OnConnect += OnGameServerConnect;
            NetClient.Instance.OnDisconnect += OnGameServerDisconnect;
            MessageDistributer.Instance.Subscribe<UserRegisterResponse>(this.OnUserRegister);
            MessageDistributer.Instance.Subscribe<UserLoginResponse>(this.OnUserLogin);
        }
        public void Dispose()
        {
            NetClient.Instance.OnConnect -= OnGameServerConnect;
            NetClient.Instance.OnDisconnect -= OnGameServerDisconnect;
            MessageDistributer.Instance.Unsubscribe<UserRegisterResponse>(this.OnUserRegister);
            MessageDistributer.Instance.Unsubscribe<UserLoginResponse>(this.OnUserLogin);
        }


        void ConvertToConnect()
        {
            NetClient.Instance.Init("127.0.0.1", 8000);
            NetClient.Instance.Connect();
        }
        public void SendRegister(string email, string name, string password)
        {
            NetMessage msg = new NetMessage();
            msg.Request = new NetMessageRequest();
            msg.Request.userRegister = new UserRegisterRequest();
            msg.Request.userRegister.Email = email;
            msg.Request.userRegister.Name = name;
            msg.Request.userRegister.Password = password;
            
            if (!NetClient.Instance.Connected)
            {
                pendingMessage = msg;
                ConvertToConnect();
            }
            else
            {
                NetClient.Instance.SendMessage(msg);
                pendingMessage = null;
            }
        }
        public void SendLogin(string email, string password)
        {
            UnityEngine.Debug.LogFormat("UserLoginRequest::user :{0} psw:{1}", email, password);
            NetMessage msg = new NetMessage();
            msg.Request = new NetMessageRequest();
            msg.Request.userLogin = new UserLoginRequest();
            msg.Request.userLogin.Email = email;
            msg.Request.userLogin.Password = password;

            if (!NetClient.Instance.Connected)
            {
                pendingMessage = msg;
                ConvertToConnect();
            }
            else
            {
                NetClient.Instance.SendMessage(msg);
                pendingMessage = null;
            }
        }
        public void OnGameServerConnect(int result, string message)
        {
            Log.InfoFormat("OnGameServerConnect: result:{0}, message:{1}", result, message);
            if(NetClient.Instance.Connected)
            {
                if(pendingMessage != null)
                {
                    NetClient.Instance.SendMessage(pendingMessage);
                    pendingMessage = null;
                }
            }
            else
            {
                // 没有连接上，就调用DisconnectNotify
                if(!this.DisconnectNotify(result, message))
                {
                    ActionPopup.Show(ActionPopupType.NetworkError, title: "Network", message: string.Format("Network error, cannot connect to server！\nresult:{0},message:{1}", result, message));
                }
            }
        }
        public void OnGameServerDisconnect(int result, string message)
        {
            this.DisconnectNotify(result, message);
        }
        bool DisconnectNotify(int result, string reason)
        {
            if(this.pendingMessage != null)
            {
                if(this.pendingMessage.Request.userRegister != null)
                {
                    if(this.OnRegister != null)
                    {
                        this.OnRegister(Result.Failed, string.Format("Server disconnected!\nresult:{0}, error:{1}", result, reason));
                    }
                }
                if(this.pendingMessage.Request.userLogin != null)
                {
                    if (this.OnLogin != null)
                    {
                        this.OnLogin(Result.Failed, string.Format("Server disconnected!\nresult:{0}, error:{1}", result, reason));
                    }
                }
                return true;
            }
            return false;
        }
        void OnUserRegister(object sender, UserRegisterResponse message)
        {

            // 一注册成功，就把服务器发回来的消息加入OnRegister中待输出
            if (this.OnRegister != null)
                this.OnRegister(message.Result, message.Errormsg);
        }
        void OnUserLogin(object sender, UserLoginResponse message)
        {
            if (this.OnLogin != null)
                this.OnLogin(message.Result, message.Errormsg);
        }


    }
}
