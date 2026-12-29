# React + Vite

This template provides a minimal setup to get React working in Vite with HMR and some ESLint rules.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Oxc](https://oxc.rs)
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/)

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

## Expanding the ESLint configuration

If you are developing a production application, we recommend using TypeScript with type-aware lint rules enabled. Check out the [TS template](https://github.com/vitejs/vite/tree/main/packages/create-vite/template-react-ts) for information on how to integrate TypeScript and [`typescript-eslint`](https://typescript-eslint.io) in your project.


## ChatGPT-style message editing and conversation rename

This UI expects the matching .NET API endpoints:

- `PUT /api/conversations/{id}` with `{ "title": "New title" }`
- `POST /api/chat/conversations/{conversationId}/messages/{messageId}/edit/stream` with `{ "content": "Revised prompt" }`

Message editing is inline: select Edit under a user message, revise it, then choose **Save & submit**. The API updates the selected user message, deletes later messages in that conversation branch, and streams a regenerated assistant response. Conversation rename is persisted through the API rather than browser local storage.

The frontend uses the existing JWT from `localStorage` for streaming requests and the existing Axios bearer-token interceptor for rename requests.
