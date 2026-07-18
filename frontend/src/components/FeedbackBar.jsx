import { useEffect } from 'react'

function FeedbackBar({ feedback, onClear }) {
    useEffect(() => {
        if (!feedback) return

        const timer = setTimeout(() => {
            onClear()
        }, 5000)

        return () => clearTimeout(timer)
    }, [feedback, onClear])

    if (!feedback) return null

    const isSuccess = feedback.type === 'success'

    return (
        <div className={`feedback-bar ${feedback.type}`}>
            {feedback.message}
        </div>
    )
}

export default FeedbackBar